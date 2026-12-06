using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Palette;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Palette;

[PacketHandler((byte)PacketType.PaletteSelect)]
internal sealed class PaletteSelectHandler : BasePacketHandler<PaletteSelectPacket>
{
    protected override bool Handle(PaletteSelectPacket packet, IPEndPoint? _)
    {
        if (packet.PlayerId == LocalID) return false;

        var player = PlayerManager.GetPlayer(packet.PlayerId);

        if (player != null) player.VacPaletteId = packet.PaletteId ?? string.Empty;

        return true;
    }
}