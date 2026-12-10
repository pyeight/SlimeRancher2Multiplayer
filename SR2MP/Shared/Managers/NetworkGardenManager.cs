using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Components.LandPlots;
using SR2MP.Packets.LandPlots;

namespace SR2MP.Shared.Managers;

internal static class NetworkGardenManager
{
    private static readonly Dictionary<string, NetworkGarden> Gardens = new();
    
    /// <summary>
    /// Who owns each garden
    /// </summary>
    internal static readonly OwnerLedger<string> Owners = new();

    private static readonly HashSet<string> PendingClaims = new();
    private static readonly Dictionary<string, GardenUpdatePacket.Entry> PendingFinalStates = new();

    private static int lastTickFrame = -1;
    private static float nextClaimFlush;
    private static float nextStateFlush;
    private const float ClaimFlushInterval = 1f;
    private const float StateFlushInterval = 5f;

    internal static void OnServerStarted()
    {
        Owners.Clear();
        PendingClaims.Clear();
        PendingFinalStates.Clear();

        foreach (var spawnResource in Object.FindObjectsOfType<SpawnResource>(true))
        {
            if (spawnResource.GetComponent<NetworkGarden>() == null)
                spawnResource.gameObject.AddComponent<NetworkGarden>();
        }

        var claimed = 0;
        foreach (var garden in Gardens.Values)
        {
            if (!garden || garden.IsHibernated)
                continue;

            garden.TakeOwnership(broadcast: false);
            claimed++;
        }

        SrLogger.LogDebug($"Host took ownership of {claimed} registered gardens on server start.");
    }

    private const float JoinHoldSeconds = 5f;

    /// <summary>
    /// A player's world loaded before they connected, so its spawners are still growing on their own
    /// </summary>
    internal static void OnJoined()
    {
        foreach (var spawnResource in Object.FindObjectsOfType<SpawnResource>(true))
        {
            if (spawnResource.GetComponent<NetworkGarden>() == null)
                spawnResource.gameObject.AddComponent<NetworkGarden>().HoldUntil = Time.unscaledTime + JoinHoldSeconds;
        }
    }

    internal static void OnDisconnected()
    {
        Owners.Clear();
        PendingClaims.Clear();
        PendingFinalStates.Clear();

        foreach (var garden in Object.FindObjectsOfType<NetworkGarden>(true))
            garden.ResetToVanilla();
    }

    internal static void Register(NetworkGarden garden)
    {
        var id = garden.Id!;
        Gardens[id] = garden;
        SrLogger.LogGarden($"Garden registered in manager: id='{id}', total={Gardens.Count}");

        var owner = Owners.OwnerOf(id);

        if (owner.Length > 0)
        {
            SrLogger.LogGarden($"Garden '{id}' restoring known owner '{owner}' on register");
            garden.SetOwner(owner);
        }
        else if (!garden.IsHibernated)
        {
            garden.TakeOwnership();
        }
    }

    internal static void Unregister(NetworkGarden garden)
    {
        if (garden.Id != null && Gardens.TryGetValue(garden.Id, out var registered) && registered == garden)
            Gardens.Remove(garden.Id);
    }

    internal static void QueueClaim(string gardenId)
        => PendingClaims.Add(gardenId);

    internal static void QueueFinalState(NetworkGarden garden)
    {
        var entry = garden.CaptureState();
        if (entry != null)
            PendingFinalStates[entry.Value.GardenId] = entry.Value;
    }

    internal static void ApplyOwnership(GardenOwnershipPacket.Entry entry)
    {
        var gardenId = entry.GardenId;

        if (!Owners.Record(gardenId, entry.OwnerId, entry.Number))
        {
            if (entry.OwnerId != LocalID && Owners.OwnerOf(gardenId) == LocalID)
                QueueClaim(gardenId);

            return;
        }

        if (!Gardens.TryGetValue(gardenId, out var garden) || !garden)
            return;

        // An empty owner is a release (the owner hibernated)
        // Others are free to take over
        if (string.IsNullOrEmpty(entry.OwnerId))
        {
            SrLogger.LogGarden($"Garden '{gardenId}' ownership release received");
            garden.OnOwnerReleased();
        }
        else
        {
            SrLogger.LogGarden($"Garden '{gardenId}' ownership claim received from '{entry.OwnerId}'");
            garden.SetOwner(entry.OwnerId);
        }
    }
    
    internal static void BroadcastRelease(string gardenId)
    {
        var released = Owners.Change(gardenId, string.Empty);

        SrLogger.LogGarden($"Broadcasting garden release: id='{gardenId}'");

        Main.SendToAllOrServer(new GardenOwnershipPacket
        {
            Entries = new List<GardenOwnershipPacket.Entry> { new() { GardenId = gardenId, OwnerId = string.Empty, Number = released.Number } }
        });
    }

    internal static void ApplyState(GardenUpdatePacket.Entry entry)
    {
        var found = Gardens.TryGetValue(entry.GardenId, out var garden) && garden;
        SrLogger.LogGarden($"Garden update received: id='{entry.GardenId}', found={found}, nextSpawnTime={entry.NextSpawnTime}, storedWater={entry.StoredWater}");
        if (found)
            garden!.ApplyUpdate(entry.NextSpawnTime, entry.StoredWater, entry.NextSpawnRipens);
    }
    
    internal static void Tick()
    {
        if (lastTickFrame == Time.frameCount)
            return;
        lastTickFrame = Time.frameCount;

        if (!Main.Server.IsRunning && !Main.Client.IsConnected)
            return;

        var now = Time.time;

        if (now >= nextClaimFlush)
        {
            nextClaimFlush = now + ClaimFlushInterval;
            FlushClaims();
        }

        if (now >= nextStateFlush)
        {
            nextStateFlush = now + StateFlushInterval;
            FlushStates();
        }
    }

    private static void FlushClaims()
    {
        if (PendingClaims.Count == 0)
            return;

        var entries = new List<GardenOwnershipPacket.Entry>(PendingClaims.Count);
        foreach (var id in PendingClaims)
        {
            var claim = Owners[id];

            if (claim.Owner == LocalID)
                entries.Add(new GardenOwnershipPacket.Entry { GardenId = id, OwnerId = LocalID, Number = claim.Number });
        }
        PendingClaims.Clear();

        if (entries.Count == 0)
            return;

        SrLogger.LogGarden($"Broadcasting {entries.Count} garden claim(s)");
        Main.SendToAllOrServer(new GardenOwnershipPacket { Entries = entries });
    }

    private static void FlushStates()
    {
        List<GardenUpdatePacket.Entry>? entries = null;

        foreach (var garden in Gardens.Values)
        {
            if (!garden || !garden.LocallyOwned || garden.IsHibernated)
                continue;

            var entry = garden.CaptureState();
            if (entry != null)
                (entries ??= new()).Add(entry.Value);
        }

        if (PendingFinalStates.Count > 0)
        {
            entries ??= new();
            entries.AddRange(PendingFinalStates.Values);
            PendingFinalStates.Clear();
        }

        if (entries != null)
        {
            SrLogger.LogGarden($"Broadcasting {entries.Count} garden state(s)");
            Main.SendToAllOrServer(new GardenUpdatePacket { Entries = entries });
        }
    }
    
    internal static void AssignOwnershipOfUnowned()
    {
        if (!Main.Server.IsRunning)
            return;

        if (SceneContext.Instance?.player == null)
            return;

        var allPlayers = new List<(string PlayerId, Vector3 Position)>
        {
            (LocalID, SceneContext.Instance.player.transform.position)
        };

        foreach (var (playerId, playerObject) in PlayerObjects)
        {
            if (playerObject)
                allPlayers.Add((playerId, playerObject.transform.position));
        }

        List<GardenOwnershipPacket.Entry>? entries = null;

        foreach (var (gardenId, known) in Owners.ToArray())
        {
            var owner = known.Owner;

            if (owner.Length == 0 || owner == LocalID || PlayerManager.CheckPlayerExists(owner))
                continue;

            Gardens.TryGetValue(gardenId, out var garden);

            var newOwner = LocalID;

            if (garden)
            {
                var position = garden!.transform.position;
                var bestDistance = float.MaxValue;

                foreach (var (playerId, playerPosition) in allPlayers)
                {
                    var distance = (playerPosition - position).sqrMagnitude;

                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    newOwner = playerId;
                }
            }

            var given = Owners.Change(gardenId, newOwner);

            SrLogger.LogGarden($"Garden '{gardenId}' reassigned from missing owner '{owner}' to '{newOwner}'");

            if (garden)
                garden!.SetOwner(newOwner);

            (entries ??= new()).Add(new GardenOwnershipPacket.Entry { GardenId = gardenId, OwnerId = newOwner, Number = given.Number });
        }

        if (entries != null)
        {
            SrLogger.LogGarden($"Broadcasting {entries.Count} garden reassignment(s) after owner left");
            Main.SendToAllOrServer(new GardenOwnershipPacket { Entries = entries });
        }
    }

    internal static void RestoreAfterTimeSkip()
    {
        foreach (var garden in Gardens.Values)
        {
            if (garden && !garden.LocallyOwned)
                garden.RestoreCachedState();
        }
    }
    
    internal static (double NextSpawnTime, float StoredWater, bool NextSpawnRipens) GetGardenSpawnState(LandPlotModel plot)
    {
        if (!plot.gameObj)
            return (0, 0, false);

        if (plot.typeId != LandPlot.Id.GARDEN)
            return (0, 0, false);
        
        var spawnResource = plot.gameObj.GetComponentInChildren<SpawnResource>();
        if (!spawnResource || spawnResource._model == null)
            return (0, 0, false);
        
        return (spawnResource._model.nextSpawnTime,
            spawnResource._model.storedWater,
            spawnResource._model.nextSpawnRipens);
    }
}