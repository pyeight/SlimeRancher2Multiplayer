using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.ActorUpdateBatch)]
internal sealed class ActorUpdateBatchHandler : BasePacketHandler<ActorUpdateBatchPacket>
{
    protected override bool Handle(ActorUpdateBatchPacket packet, IPEndPoint? _)
    {
        if (packet.SenderId == LocalID)
            return false;

        foreach (var update in packet.Updates)
            Apply(update);

        return true;
    }

    /// <summary>
    /// Applies one actor's update
    /// </summary>
    private static void Apply(ActorUpdate update)
    {
        if (!ActorManager.Actors.TryGetValue(update.ActorId.Value, out var model))
            return;

        var actor = model.Cast<ActorModel>();

        actor.lastPosition = update.Position;
        actor.lastRotation = update.Rotation;

        if (!actor.TryGetNetworkComponent(out var networkComponent))
            return;

        networkComponent.OnNetworkWorldUpdate(update);

        if (networkComponent.RegionMember?._hibernating == true)
        {
            networkComponent.transform.SetPositionAndRotation(update.Position, update.Rotation);
        }
    }
}