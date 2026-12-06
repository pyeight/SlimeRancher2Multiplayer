using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Net;
using SR2MP.Packets.Player;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Player;

[PacketHandler((byte)PacketType.PlayerIndex, HandlerType.Client)]
internal sealed class PlayerIndexHandler : BasePacketHandler<PlayerIndexPacket>
{
    protected override bool Handle(PlayerIndexPacket packet, IPEndPoint? _)
    {
        PlayerIndex.ClientApply(packet.Entries);

        return false;
    }
}