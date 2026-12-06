using System.Net;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Palette;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Palette;

[PacketHandler((byte)PacketType.PaletteUnlock)]
internal sealed class PaletteUnlockHandler : BasePacketHandler<PaletteUnlockPacket>
{
    protected override bool Handle(PaletteUnlockPacket packet, IPEndPoint? _)
    {
        var director = NetworkPaletteManager.Director;
        var palette  = NetworkPaletteManager.FindPalette(packet.ID);

        if (director == null || palette == null) return true;

        HandlingPacket = true;

        try
        {
            director.SetOwned(palette);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}