using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Actor;

[PacketHandler(packetType: (byte)PacketType.ActorUnload)]
internal sealed class ActorUnloadHandler : BasePacketHandler<ActorUnloadPacket>
{
    protected override bool Handle(ActorUnloadPacket packet, IPEndPoint? _)
    {
        var id = packet.ActorId.Value;

        if (!NetworkActorManager.Owners.Record(id, string.Empty, packet.Number)) return true;

        NetworkActorManager.Adopt(id);

        if (!ActorManager.Actors.TryGetValue(id, out var actor) || !actor.TryGetNetworkComponent(out var component)) return true;

        var region = component.RegionMember;

        if (!region || region!._hibernating) return true;

        if (NetworkActorManager.IsNearestPlayer(component.transform.position, packet.SenderId))
            NetworkActorManager.ClaimOwnership(packet.ActorId);

        return true;
    }
}