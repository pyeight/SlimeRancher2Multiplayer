using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.LandPlots;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.LandPlots;

[PacketHandler((byte)PacketType.IncineratorUpdate)]
internal sealed class IncineratorUpdate : BasePacketHandler<IncineratorUpdatePacket>
{
    protected override bool Handle(IncineratorUpdatePacket packet, IPEndPoint? _)
    {
        if (!GameState.landPlots.TryGetValue(packet.IncineratorId, out var model))
            return true;

        if (model.gameObj)
        {
            var landPlotComponent = model.gameObj.GetComponentInChildren<LandPlot>();
            var ashSource = landPlotComponent.GetComponentInChildren<FillableAshSource>();

            HandlingPacket = true;
            ashSource.AddAsh(packet.Amount);
            HandlingPacket = false;
        }

        return true;
    }
}