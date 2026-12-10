using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Geyser;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Geyser;

[PacketHandler(packetType: (byte)PacketType.GeyserTrigger)]
internal sealed class GeyserTriggerHandler : BasePacketHandler<GeyserTriggerPacket>
{
    protected override bool Handle(GeyserTriggerPacket packet, IPEndPoint? _)
    {
        var body = GameObject.Find(packet.ObjectPath);

        if (!body) return true;

        var geyser = body.GetComponent<Il2Cpp.Geyser>();

        HandlingPacket = true;

        try
        {
            geyser.StartCoroutine(geyser.RunGeyser(packet.Duration));
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}