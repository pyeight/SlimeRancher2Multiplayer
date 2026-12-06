using System.Collections;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Shared.Managers;

internal sealed partial class NetworkActorManager
{
    public readonly Dictionary<long, IdentifiableModel> Actors = new();
    public readonly Dictionary<int, IdentifiableType> ActorTypes = new();

    public static int GetPersistentID(IdentifiableType type)
        => GameContext.Instance.AutoSaveDirector._saveReferenceTranslation.GetPersistenceId(type);

    internal void Initialize(GameContext context)
    {
        ActorTypes.Clear();
        Actors.Clear();

        foreach (var type in context.AutoSaveDirector._saveReferenceTranslation._identifiableTypeLookup)
            ActorTypes.TryAdd(GetPersistentID(type.value), type.value);

        ActorTypes[-1] = null!;

        StartCoroutine(ZoneLoadingLoop());
        StartCoroutine(ZoneLoop());
        StartCoroutine(OwnUnownedSlimesLoop());
        StartCoroutine(ActorQueueLoop());
        StartCoroutine(RadiancyGuardLoop());
    }

    private IEnumerator ActorQueueLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.25f);

            if (!Main.Server.IsRunning && !Main.Client.IsConnected)
            {
                ActorQueue.Clear();
                continue;
            }

            ActorQueue.Process();
        }
    }

    private static bool InPlayingSession
        => (Main.Server.IsRunning || Main.Client.IsConnected)
           && SystemContext.Instance.SceneLoader.IsCurrentSceneGroupGameplay();

    private static IEnumerator RadiancyGuardLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(3f);

            if (!InPlayingSession) continue;

            try
            {
                SlimeRadiancy.Repair();
            }
            catch (Exception ex)
            {
                SrLogger.LogDebug($"Radiance check failed: {ex.Message}");
            }
        }
    }

    private IEnumerator OwnUnownedSlimesLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(2f);

            if (!InPlayingSession || SceneContext.Instance?.player == null) continue;

            TakeOwnershipOfNearby(true);
        }
    }

    private static IEnumerator ZoneLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);

            NetworkZoneManager.Refresh();

            try
            {
                NetworkRanchManager.Tick();
            }
            catch (Exception ex)
            {
                SrLogger.LogDebug($"Ranch guard failed: {ex.Message}");
            }
        }
    }

    private IEnumerator ZoneLoadingLoop()
    {
        while (true)
        {
            yield return new WaitForSceneGroupLoad(waitWhileLoading: false);

            NetworkZoneManager.Rebuilding = true;

            yield return new WaitForSceneGroupLoad();

            try
            {
                RebuildLoadedZone();
            }
            finally
            {
                NetworkZoneManager.Rebuilding = false;
            }
        }
    }

    private void RebuildLoadedZone()
    {
        if (!InPlayingSession) return;

        var model = SceneContext.Instance?.GameModel;

        if (!model) return;

        RebuildZoneActors(model!, SystemContext.Instance.SceneLoader.CurrentSceneGroup);

        TakeOwnershipOfNearby(false, true);

        try
        {
            SlimeRadiancy.Repair();
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Radiance check after a zone load failed: {ex.Message}");
        }
    }

    private void RebuildZoneActors(GameModel gameModel, SceneGroup zone)
    {
        foreach (var entry in gameModel.identifiables)
        {
            var identifiable = entry.value;

            if (identifiable.ident.IsPlayer || identifiable.TryCast<ActorModel>() == null) continue;

            var leftover = identifiable.GetGameObject();

            if (!leftover) continue;

            Object.Destroy(leftover);
            Actors.Remove(identifiable.actorId.Value);
        }

        foreach (var entry in gameModel.identifiables)
        {
            var identifiable = entry.value;

            if (identifiable.ident.IsPlayer) continue;

            var actor = identifiable.TryCast<ActorModel>();

            if (actor == null || !actor.ident.prefab || identifiable.sceneGroup != zone) continue;

            HandlingPacket = true;
            var body = InstantiationHelpers.InstantiateActorFromModel(actor);
            HandlingPacket = false;

            if (!body) continue;

            var network = body.AddComponent<NetworkActor>();

            network.previousPosition = network.nextPosition = actor.lastPosition;
            network.previousRotation = network.nextRotation = actor.lastRotation;

            Actors.Add(actor.actorId.Value, actor);
        }
    }

    private static bool ActorIDAlreadyInUse(ActorId id)
        => SceneContext.Instance?.GameModel?.TryGetIdentifiableModel(id, out _) ?? false;

    /// <summary>
    /// The largest actor id from <paramref name="min"/> to below <paramref name="max"/>, or <paramref name="min"/>
    /// </summary>
    public static long HighestActorIdBetween(long min, long max)
    {
        var highest = min;

        foreach (var entry in GameState.identifiables)
        {
            var id = entry.value.actorId.Value;

            if (id >= min && id < max && id > highest) highest = id;
        }

        return highest;
    }

    internal void TakeOwnershipOfNearby(bool onlyUnownedSlimes = false, bool onlyIfNearest = false)
    {
        var boundsSize = new Vector3(600, 1250, 600);
        var ownershipBoundsSize = new Vector3(200, 1250, 200);
        var bounds = new Bounds(SceneContext.Instance.player.transform.position, boundsSize);

        foreach (var actor in Actors.Values.ToArray())
        {
            try
            {
                if (actor == null)
                    continue;

                if (!bounds.Contains(actor.lastPosition))
                    continue;

                if (!actor.TryGetNetworkComponent(out var netActor))
                    continue;

                if (onlyIfNearest && !IsNearestPlayer(actor.lastPosition, null))
                    continue;

                if (onlyUnownedSlimes)
                {
                    if (netActor.LocallyOwned)
                        continue;

                    if (netActor.RegionMember?._hibernating == true)
                        continue;

                    var ownerId = netActor.CurrentOwnerId;
                    var ownerExists = !string.IsNullOrEmpty(ownerId) && PlayerManager.CheckPlayerExists(ownerId);

                    if (netActor.isPlort && !ownerExists && !string.IsNullOrEmpty(ownerId) && Main.Server.IsRunning)
                    {
                        try { Destroyer.DestroyAny(actor.GetGameObject(), "SR2MP.UnownedSlimeOwnership"); } catch { /* ignored */ }
                        continue;
                    }

                    if (ownerExists
                        && PlayerObjects.TryGetValue(ownerId, out var playerObj)
                        && playerObj
                        && new Bounds(playerObj.transform.position, ownershipBoundsSize).Contains(actor.lastPosition))
                        continue;

                    if (ownerExists && !IsNearestPlayer(actor.lastPosition, null, ownerId))
                        continue;
                }

                var actorId = netActor.ActorId;
                if (actorId.Value == 0)
                    continue;

                ClaimOwnership(actorId);
            }
            catch { /* ignored */ }
        }
    }
    
    internal void AssignOwnershipOfUnowned()
    {
        if (SceneContext.Instance?.player == null)
            return;

        var bounds = new Vector3(600, 1250, 600);

        var allPlayers = new List<(string PlayerId, Vector3 Position)>
        {
            (LocalID, SceneContext.Instance.player.transform.position)
        };

        foreach (var (playerId, playerObject) in PlayerObjects)
        {
            if (playerObject)
                allPlayers.Add((playerId, playerObject.transform.position));
        }

        foreach (var actor in Actors.Values.ToArray())
        {
            try
            {
                if (actor == null)
                    continue;

                if (!actor.TryGetNetworkComponent(out var netActor))
                    continue;

                if (netActor.CurrentOwnerId == LocalID || PlayerManager.CheckPlayerExists(netActor.CurrentOwnerId))
                    continue;

                var actorId = netActor.ActorId;
                if (actorId.Value == 0)
                    continue;

                var position = actor.lastPosition;
                string? newOwner = null;
                var bestDistance = float.MaxValue;

                foreach (var (playerId, playerPosition) in allPlayers)
                {
                    if (!new Bounds(playerPosition, bounds).Contains(position))
                        continue;

                    var distance = (playerPosition - position).sqrMagnitude;

                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    newOwner = playerId;
                }

                if (newOwner == null)
                    continue;

                GiveTo(actorId, newOwner);
            }
            catch { /* ignored */ }
        }
    }

    /// <summary>
    /// Every model in the world of the given kind
    /// </summary>
    public static T[] AllModelsOfType<T>() where T : IdentifiableModel
    {
        var models = sceneContext?.GameModel?.identifiables;

        if (models == null) return Array.Empty<T>();

        var found = new List<T>();

        foreach (var entry in models)
        {
            if (entry.value.TryCast<T>() is { } match) found.Add(match);
        }
        
        return found.ToArray();
    }
}