using Il2CppInterop.Runtime.Attributes;
using Il2CppMonomiPark.SlimeRancher.Slime;
using Il2CppMonomiPark.SlimeRancher.Slime.Hyper;
using Il2CppMonomiPark.SlimeRancher.Slime.Portal;
using Il2CppMonomiPark.SlimeRancher.Slime.Tangle;
using SR2MP.Packets.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Components.Actor;

/// <summary>
/// Slime AI gating stuff
/// </summary>
internal sealed partial class NetworkActor
{
    private SubbehaviourPlexer? plexer;
    private bool vanillaPlexerEnabled;

    private Subbehaviour[]? behaviours;

    private int sentBehaviour = -2;
    private byte sentState;
    private int shownBehaviour = -1;
    private byte shownState;

    private float nextTimerSend;
    private float timerSendJitter = -1f;
    private bool hasPlexerGate;

    private GameObject? claimedTarget;
    private float claimedTargetAt = -100f;

    /// <summary>
    /// The last timers the owner sent
    /// </summary>
    internal List<SlimeTimersPacket.Timer>? ReceivedTimers;

    private const float TimerSendSeconds = 3f;
    private const float TargetClaimRadius = 9f;
    private const float PortalClaimRadius = 40f;
    private const float TargetReclaimSeconds = 4f;

    private void InitializeSlimeAi()
    {
        plexer = GetComponent<SubbehaviourPlexer>();

        if (plexer == null) return;

        vanillaPlexerEnabled = plexer.enabled;
        hasPlexerGate = true;
    }

    /// <summary>
    /// Switches the slime's AI on or off (matching ownership)
    /// </summary>
    private void ApplySlimeAiGate()
    {
        if (!hasPlexerGate || plexer == null) return;

        try
        {
            var run = (LocallyOwned || !InSession || !Main.SlimeAiGate) && vanillaPlexerEnabled;

            if (plexer.enabled != run)
                plexer.enabled = run;

            if (LocallyOwned)
                ApplyReceivedTimers();
            else
                sentBehaviour = -2;
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Could not gate the AI of {ActorId.Value}: {ex.Message}");
        }
    }

    private static bool InSession => Main.Server.IsRunning || Main.Client.IsConnected;

    private void RestoreSlimeAiOutsideSession()
    {
        if (!hasPlexerGate || plexer == null || plexer.enabled || !vanillaPlexerEnabled || (InSession && Main.SlimeAiGate)) return;

        try { plexer.enabled = true; }
        catch (Exception) { /* silence */ }
    }

    private void ResetSlimeAiToVanilla()
    {
        if (!hasPlexerGate || plexer == null) return;

        try { plexer.enabled = vanillaPlexerEnabled; }
        catch (Exception) { /* silence */ }
    }

    [HideFromIl2Cpp]
    private Subbehaviour[] Behaviours()
    {
        if (behaviours != null) return behaviours;

        var list = plexer?._subbehaviors;

        behaviours = list == null ? Array.Empty<Subbehaviour>() : list.ToArray();

        return behaviours;
    }

    private int IndexOf(Subbehaviour? behaviour)
    {
        if (behaviour == null) return -1;

        var all = Behaviours();

        for (var i = 0; i < all.Length; i++)
            if (all[i] != null && all[i].Pointer == behaviour.Pointer)
                return i;

        return -1;
    }

    #region Owner: tell everyone

    private void UpdateSlimeAiOwner()
    {
        if (!hasPlexerGate || plexer == null || !plexer.enabled) return;

        var current = plexer._currBehavior;
        var index = IndexOf(current);
        var state = StateOf(current);

        if (index != sentBehaviour || state != sentState)
        {
            sentBehaviour = index;
            sentState = state;

            if (ActorId.Value != 0)
                Main.SendToAllOrServer(new SlimeBehaviourPacket { ActorId = ActorId, Behaviour = (sbyte)index, State = state });

            nextTimerSend = 0f;
        }

        ClaimBehaviourTarget(current);

        if (UnityEngine.Time.unscaledTime >= nextTimerSend)
        {
            if (timerSendJitter < 0f) timerSendJitter = UnityEngine.Random.Range(0f, 1.5f);

            nextTimerSend = UnityEngine.Time.unscaledTime + TimerSendSeconds + timerSendJitter;

            SendSlimeTimers();
        }
    }

    /// <summary>
    /// The stage a behaviour is in
    /// </summary>
    private static byte StateOf(Subbehaviour? behaviour)
    {
        var hyper = behaviour?.TryCast<SlimeHoverAndDash>();

        if (hyper != null) return (byte)hyper.DashState;

        var daze = behaviour?.TryCast<DazePeriodically>();

        if (daze != null) return (byte)daze._mode;

        var boom = behaviour?.TryCast<BoomSlimeExplode>();

        return boom == null ? (byte)0 : (byte)boom._state;
    }

    internal void SendTimersSoon() => ExecuteInTicks(SendSlimeTimers, 5);

    private void SendSlimeTimers()
    {
        if (ActorId.Value == 0) return;

        var timers = SlimeTimers.Capture(plexer, Behaviours());

        if (timers.Count == 0) return;

        Main.SendToAllOrServer(new SlimeTimersPacket { ActorId = ActorId, Timers = timers });
    }

    /// <summary>
    /// Takes over the actor a behaviour is heading for, before it gets there
    /// </summary>
    private void ClaimBehaviourTarget(Subbehaviour? behaviour)
    {
        var target = SlimeBehaviourReplay.TargetOf(behaviour);

        if (target == null || target == claimedTarget && UnityEngine.Time.unscaledTime - claimedTargetAt < TargetReclaimSeconds) return;

        var reaches = behaviour!.TryCast<CreatePortals>() != null || behaviour.TryCast<GroundVine>() != null || behaviour.TryCast<TentacleGrapple>() != null;
        var radius = reaches ? PortalClaimRadius : TargetClaimRadius;

        if ((target.transform.position - transform.position).sqrMagnitude > radius * radius) return;

        claimedTarget = target;
        claimedTargetAt = UnityEngine.Time.unscaledTime;

        NetworkActorManager.ClaimForEffect(target);
    }

    #endregion

    #region Everyone else: show it

    /// <summary>
    /// Mirrors the behaviour someone else simulated
    /// </summary>
    internal void ApplyMirroredBehaviour(int index, byte state)
    {
        if (!hasPlexerGate || plexer == null || LocallyOwned) return;

        var all = Behaviours();
        var next = index >= 0 && index < all.Length ? all[index] : null;
        var previous = shownBehaviour >= 0 && shownBehaviour < all.Length ? all[shownBehaviour] : null;

        SlimeBehaviourReplay.Show(previous, next, shownBehaviour != index, shownState, state);

        shownBehaviour = index;
        shownState = state;
    }

    /// <summary>
    /// Stores received timers
    /// </summary>
    [HideFromIl2Cpp]
    internal void StoreTimers(List<SlimeTimersPacket.Timer> timers)
    {
        ReceivedTimers = timers;

        if (plexer != null)
            SlimeTimers.Apply(plexer, Behaviours(), timers);
    }

    private void ApplyReceivedTimers()
    {
        if (ReceivedTimers == null || plexer == null) return;

        SlimeTimers.Apply(plexer, Behaviours(), ReceivedTimers);

        ReceivedTimers = null;
    }

    #endregion
}