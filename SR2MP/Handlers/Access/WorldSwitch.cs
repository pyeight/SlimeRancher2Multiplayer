using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Switch;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.Access;

[PacketHandler(packetType: (byte)PacketType.SwitchActivate)]
internal sealed class WorldSwitchHandler : BasePacketHandler<WorldSwitchPacket>
{
    protected override bool Handle(WorldSwitchPacket packet, IPEndPoint? _)
    {
        SwitchSync.Apply(packet.ID, packet.State, packet.Immediate, rebind: false);

        return true;
    }
}