using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.ResourceShake)]
internal sealed class ResourceShakeHandler : BasePacketHandler<ResourceShakePacket>
{
    protected override bool Handle(ResourceShakePacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model))
            return true;

        if (!model.Cast<ActorModel>().TryGetNetworkComponent(out var networkComponent))
            return true;

        networkComponent.ShakeForRelease(packet.Duration);

        return true;
    }
}