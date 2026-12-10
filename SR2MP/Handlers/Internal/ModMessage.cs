using System.Net;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.ModMessage)]
internal sealed class ModMessageHandler : BasePacketHandler<ModMessagePacket>
{
    protected override bool Handle(ModMessagePacket packet, IPEndPoint? clientEp)
    {
        if (packet.HostOnly && !IsServerSide)
            return false;

        SR2MP.Api.ModMessage.Deliver(packet.Kind, packet.SenderId, packet.Data);

        return !packet.HostOnly;
    }
}