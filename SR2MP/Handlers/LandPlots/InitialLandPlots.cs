using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.LandPlots;

[PacketHandler((byte)PacketType.InitialLandPlots, HandlerType.Client)]
internal sealed class InitialLandPlotsHandler : BasePacketHandler<InitialLandPlotsPacket>
{
    protected override bool Handle(InitialLandPlotsPacket packet, IPEndPoint? _)
    {
        foreach (var plot in packet.LandPlots)
        {
            try
            {
                NetworkLandPlotManager.ApplyOrQueue(plot);
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Failed to apply initial land plot for {plot.ID}: {ex.Message}");
            }
        }

        return false;
    }
}