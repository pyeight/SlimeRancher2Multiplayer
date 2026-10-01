using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.World;

namespace SR2MP.Shared.Managers;

internal static class NetworkPlortDepositorManager
{
    private static readonly Dictionary<string, int> PendingStates = new();

    static NetworkPlortDepositorManager()
    {
        Main.Server.OnServerStarted +=      PendingStates.Clear;
        Main.Client.OnConnected     += _ => PendingStates.Clear();
        Main.Client.OnDisconnected  +=      PendingStates.Clear;
    }

    /// <summary>
    /// Plort Depositors received that have no model.
    /// </summary>
    internal static IReadOnlyDictionary<string, int> PendingDepositorStates => PendingStates;

    private static string? ResolveId(PlortDepositor depositor, PlortDepositorModel? model)
    {
        var depositors = SceneContext.Instance.GameModel?.depositors;
        if (depositors == null)
            return null;

        var id = depositor.Id;
        if (!string.IsNullOrEmpty(id) && depositors.ContainsKey(id))
            return id;

        if (model == null)
            return null;

        foreach (var pair in depositors)
        {
            if (pair.value != null && pair.value.Pointer == model.Pointer)
                return pair.key;
        }

        return null;
    }
    
    /// <summary>
    /// Broadcasts a slot's fill state
    /// </summary>
    internal static void Broadcast(PlortDepositor depositor)
    {
        var model = depositor._model;
        if (model == null)
            return;

        var id = ResolveId(depositor, model);
        if (string.IsNullOrEmpty(id))
            return;

        Main.SendToAllOrServer(new PlortDepositorPacket
        {
            ID = id,
            AmountDeposited = model.AmountDeposited
        });
    }

    /// <summary>
    /// Applies a received fill amount
    /// or caches it when the depositor's model does not exist yet.
    /// </summary>
    internal static void ApplyState(string id, int amountDeposited, bool instant = false)
    {
        var depositors = SceneContext.Instance.GameModel?.depositors;
        if (depositors == null || !depositors.TryGetValue(id, out var model) || model == null)
        {
            PendingStates[id] = amountDeposited;
            return;
        }

        PendingStates.Remove(id);

        if (model.AmountDeposited == amountDeposited)
            return;

        model.AmountDeposited = amountDeposited;

        if (!model._gameObject)
            return;

        try
        {
            model.NotifyParticipants();
        }
        catch { /* silence */ }

        var depositor = model._gameObject.GetComponent<PlortDepositor>();
        if (!depositor)
            return;

        depositor.OnFilledChangedFromModel();
        PlayFX(depositor, amountDeposited, instant);

        // the lock only re-evaluates when told to,
        // it requires an extra invitation
        depositor._puzLockable?.NotifySlotChanged(false);
    }
    
    private static void PlayFX(PlortDepositor depositor, int amountDeposited, bool instant)
    {
        var fx = depositor._plortDepositorFX;
        if (!fx)
            return;

        var max = depositor.FillAmount;
        var transform = depositor.transform;

        try
        {
            fx.DepositPlort(amountDeposited, max, transform.position, transform.rotation, instant);

            if (amountDeposited < max)
                return;

            fx.FillDepositor(instant);
            depositor.ActivateOnFill();
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Plort depositor FX failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Applies a pending state to a depositor that just got a model.
    /// </summary>
    internal static void ApplyPendingState(PlortDepositor depositor, PlortDepositorModel? model)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (model == null || PendingStates.Count == 0) return;

        var id = ResolveId(depositor, model);
        if (id == null || !PendingStates.Remove(id, out var amountDeposited))
            return;

        if (model.AmountDeposited == amountDeposited)
            return;

        HandlingPacket = true;
        try
        {
            model.AmountDeposited = amountDeposited;
            depositor.OnFilledChangedFromModel();
            model.NotifyParticipants();
        }
        finally
        {
            HandlingPacket = false;
        }
    }
}
