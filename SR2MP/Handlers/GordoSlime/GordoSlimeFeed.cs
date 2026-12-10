using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.GordoSlime;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.GordoSlime;

[PacketHandler((byte)PacketType.GordoSlimeFeed)]
internal sealed class GordoSlimeFeedHandler : BasePacketHandler<GordoSlimeFeedPacket>
{
    protected override bool Handle(GordoSlimeFeedPacket packet, IPEndPoint? _)
    {
        var model = GordoSlimeModels.Fetch(packet.ID,
            () => GordoSlimeModels.Blank(packet.NewFoodCount, packet.RequiredFoodCount, packet.GordoSlimeType));

        model.GordoEatenCount = packet.NewFoodCount;

        NetworkGordoSlimeManager.ApplyFeed(model, packet.Favourite);

        return true;
    }
}