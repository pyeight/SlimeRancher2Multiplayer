using System.Net;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Palette;

[PacketHandler((byte)PacketType.InitialPalettes, HandlerType.Client)]
internal sealed class InitialPalettesHandler : BasePacketHandler<InitialPalettesPacket>
{
    protected override bool Handle(InitialPalettesPacket packet, IPEndPoint? _)
    {
        var director = NetworkPaletteManager.Director;

        if (director == null) return false;

        HandlingPacket = true;

        try
        {
            foreach (var id in packet.Owned)
            {
                var palette = id == null ? null : NetworkPaletteManager.FindPalette(id);

                if (palette != null) director.SetOwned(palette);
            }
        }
        finally
        {
            HandlingPacket = false;
        }

        return false;
    }
}