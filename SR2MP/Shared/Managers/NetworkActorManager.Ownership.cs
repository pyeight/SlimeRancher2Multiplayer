using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Who may take over an actor and who not, to prevent clashes 
/// </summary>
internal sealed partial class NetworkActorManager
{
    /// <summary>
    /// Who owns each actor
    /// </summary>
    internal static readonly OwnerLedger<long> Owners = new();

    /// <summary>
    /// How much farther a live owner has to be for the actor to change hands
    /// </summary>
    private const float Hysteresis = 25f;

    /// <summary>
    /// Whether we should take <paramref name="position"/> over
    /// </summary>
    internal static bool IsNearestPlayer(Vector3 position, string? ignoredOwner, string? liveOwner = null)
    {
        var localPlayer = SceneContext.Instance?.player;

        if (!localPlayer) return true;

        var group = NetworkSceneManager.PersistentIdOf(SystemContext.Instance.SceneLoader.CurrentSceneGroup);
        var ownPos  = (localPlayer!.transform.position - position).sqrMagnitude;

        foreach (var (id, obj) in PlayerObjects)
        {
            if (id == LocalID || id == ignoredOwner || !obj) continue;

            var remote = PlayerManager.GetPlayer(id);

            if (remote == null || (group >= 0 && remote.SceneGroup != group)) continue;

            var otherPos = (obj.transform.position - position).sqrMagnitude;

            if (id == liveOwner)
            {
                var margin = Mathf.Sqrt(otherPos) - Hysteresis;

                if (margin > 0f) otherPos = margin * margin;
                else             otherPos = 0f;
            }

            if (otherPos < ownPos || (Mathf.Approximately(otherPos, ownPos) && string.CompareOrdinal(id, LocalID) < 0)) return false;
        }

        return true;
    }

    /// <summary>
    /// Whether another valid player owns this actor
    /// </summary>
    internal static bool HasLiveOwner(NetworkActor actor)
    {
        var owner = actor.CurrentOwnerId;

        return !string.IsNullOrEmpty(owner) && owner != LocalID && PlayerManager.CheckPlayerExists(owner);
    }

    /// <summary>
    /// Claims the ownership of an actor
    /// </summary>
    internal static void ClaimOwnership(ActorId actorId) => GiveTo(actorId, LocalID);

    /// <summary>
    /// Hands an actor to <paramref name="owner"/> any notifies everyone
    /// </summary>
    internal static void GiveTo(ActorId actorId, string owner)
    {
        var entry = Owners.Change(actorId.Value, owner);

        Adopt(actorId.Value);
        Main.SendToAllOrServer(new ActorTransferPacket { ActorId = actorId, OwnerId = owner, Number = entry.Number });
    }

    /// <summary>
    /// Let's go of an actor we stopped simulating
    /// </summary>
    internal static void Release(ActorId actorId)
    {
        var entry = Owners.Change(actorId.Value, string.Empty);

        Adopt(actorId.Value);
        Main.SendToAllOrServer(new ActorUnloadPacket { ActorId = actorId, SenderId = LocalID, Number = entry.Number });
    }

    /// <summary>
    /// Applies a change of owner someone sent, if it is newer than what we know
    /// </summary>
    internal static void ApplyTransfer(ActorTransferPacket packet)
    {
        var id = packet.ActorId.Value;

        if (Owners.Record(id, packet.OwnerId, packet.Number))
        {
            Adopt(id);
            return;
        }

        var ours = Owners[id];

        if (packet.OwnerId != LocalID && ours.Owner == LocalID)
            Main.SendToAllOrServer(new ActorTransferPacket { ActorId = packet.ActorId, OwnerId = LocalID, Number = ours.Number });
    }

    /// <summary>
    /// Claims the ownership of the thing a locally owned actor is gonna interact with "soon" (subbehaviour)
    /// </summary>
    internal static bool ClaimForEffect(GameObject target)
    {
        var network = target ? target.GetComponent<NetworkActor>() : null;

        if (network == null) return false;
        if (network.LocallyOwned) return true;

        var id = network.ActorId;

        if (id.Value == 0) return false;

        var vacuumable = target.GetComponent<Vacuumable>();

        if (vacuumable != null && (vacuumable.IsHeld() || vacuumable.IsCaptive())) return false;

        ClaimOwnership(id);

        return true;
    }

    /// <summary>
    /// Whether something was set in motion by this machine: the local player, or an actor this machine owns
    /// </summary>
    internal static bool IsLocal(GameObject? obj)
    {
        if (!obj) return false;

        if (SceneContext.Instance?.player is { } player && obj!.transform.IsChildOf(player.transform)) return true;

        var network = obj!.GetComponentInParent<NetworkActor>();

        return network != null && network.LocallyOwned;
    }
}