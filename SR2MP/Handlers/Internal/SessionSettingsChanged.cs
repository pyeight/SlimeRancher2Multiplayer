using System.Net;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Session;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.SessionSettings, HandlerType.Client)]
internal sealed class SessionSettingsHandler : BasePacketHandler<SessionSettingsPacket>
{
    protected override bool Handle(SessionSettingsPacket packet, IPEndPoint? _)
    {
        SessionSettings.Apply(packet.AllowCheats, packet.VoiceProximity, packet.SeparateUpgrades, packet.ChangedBy);

        return false;
    }
}