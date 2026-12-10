using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.Map;

[PacketHandler((byte)PacketType.InitialMapEntries, HandlerType.Client)]
internal sealed class InitialMapLoadHandler : BasePacketHandler<InitialMapPacket>
{
    protected override bool Handle(InitialMapPacket packet, IPEndPoint? _)
    {
        MapEvents.ReplaceAll(packet.UnlockedNodes);
        MapEvents.ReplaceZones(packet.DiscoveredZones);

        return false;
    }
}