using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.Access;

[PacketHandler((byte)PacketType.InitialSwitches, HandlerType.Client)]
internal sealed class InitialSwitchesHandler : BasePacketHandler<InitialSwitchesPacket>
{
    protected override bool Handle(InitialSwitchesPacket packet, IPEndPoint? _)
    {
        foreach (var entry in packet.Switches)
            SwitchSync.Apply(entry.ID, entry.State, true, rebind: true);

        return false;
    }
}