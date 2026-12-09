using SR2MP.Packets.World;

namespace SR2MP.Shared.Managers;

internal readonly record struct HydroShowerState(int DepositedAmount, double WaterUntil, double NextShower);

internal static class NetworkHydroShowerManager
{
    private static readonly Dictionary<string, HydroShowerState> States = new();
    private static readonly Dictionary<string, SlimeActivatedHydroShower> Showers = new();

    static NetworkHydroShowerManager()
    {
        Main.Server.OnServerStarted +=      States.Clear;
        Main.Client.OnConnected     += _ => States.Clear();
        Main.Client.OnDisconnected  +=      States.Clear;
    }

    /// <summary>
    /// Every shower state known in this session, by shower id
    /// </summary>
    internal static IReadOnlyDictionary<string, HydroShowerState> CurrentStates()
    {
        foreach (var (id, shower) in Showers.ToList())
        {
            if (shower) States[id] = Read(shower);
            else Showers.Remove(id);
        }

        return States;
    }

    private static bool InSession => Main.Server.IsRunning || Main.Client.IsConnected;

    /// <summary>
    /// A shower's id, its gadget for a placed one, otherwise its path
    /// </summary>
    private static string IdOf(SlimeActivatedHydroShower shower)
    {
        var gadget = shower.GetComponentInParent<Gadget>(true);

        return gadget ? $"gadget{gadget.GetActorId().Value}" : shower.gameObject.HierarchyPath();
    }

    private static HydroShowerState Read(SlimeActivatedHydroShower shower)
        => new(shower._depositedSlimeAmount, shower._waterUntil, shower._nextShower);

    /// <summary>
    /// Registers a shower
    /// </summary>
    internal static void Register(SlimeActivatedHydroShower shower)
    {
        var id = IdOf(shower);
        Showers[id] = shower;

        if (!InSession) return;

        if (States.TryGetValue(id, out var state))
            Apply(shower, state, false);
        else if (Main.Server.IsRunning)
            States[id] = Read(shower);
    }

    /// <summary>
    /// Broadcasts an update
    /// </summary>
    internal static void Broadcast(SlimeActivatedHydroShower shower, IdentifiableType type, bool filled)
    {
        var id = IdOf(shower);
        var state = Read(shower);

        Showers[id] = shower;
        States[id] = state;

        Main.SendToAllOrServer(new HydroShowerDepositPacket
        {
            ID              = id,
            Identifiable    = NetworkActorManager.GetPersistentID(type),
            Filled          = filled,
            DepositedAmount = state.DepositedAmount,
            WaterUntil      = state.WaterUntil,
            NextShower      = state.NextShower
        });
    }

    /// <summary>
    /// Applies a received deposit
    /// </summary>
    internal static void ApplyDeposit(HydroShowerDepositPacket packet)
    {
        var state = new HydroShowerState(packet.DepositedAmount, packet.WaterUntil, packet.NextShower);
        States[packet.ID] = state;

        if (!TryGetShower(packet.ID, out var shower)) return;

        var fx = shower._slimeDepositorFX;
        if (fx && ActorManager.ActorTypes.TryGetValue(packet.Identifiable, out var type) && type)
            fx.SlimesDeposited(type);

        Apply(shower, state, packet.Filled);
    }

    /// <summary>
    /// Applies a state from the host
    /// </summary>
    internal static void ApplyState(string id, HydroShowerState state)
    {
        States[id] = state;

        if (TryGetShower(id, out var shower))
            Apply(shower, state, false);
    }

    private static bool TryGetShower(string id, out SlimeActivatedHydroShower shower)
    {
        if (Showers.TryGetValue(id, out shower!) && shower) return true;

        Showers.Remove(id);
        shower = null!;

        if (!id.StartsWith('/')) return false;

        var body = GameObject.Find(id);
        if (!body) return false;

        shower = body.GetComponent<SlimeActivatedHydroShower>();
        if (!shower) return false;

        Showers[id] = shower;
        return true;
    }

    private static void Apply(SlimeActivatedHydroShower shower, HydroShowerState state, bool filled)
    {
        var time = shower._timeDir ? shower._timeDir : SceneContext.Instance.TimeDirector;
        var running = time && !time.HasReached(state.WaterUntil);

        HandlingPacket = true;
        try
        {
            shower._depositedSlimeAmount = state.DepositedAmount;

            if (filled || (running && !shower._isPlaying))
            {
                shower._nextShower = 0;
                shower.OnFilled(shower.gameObject);
            }

            shower._waterUntil = state.WaterUntil;
            shower._nextShower = state.NextShower;
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Hydro shower state failed: {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }
    }
}