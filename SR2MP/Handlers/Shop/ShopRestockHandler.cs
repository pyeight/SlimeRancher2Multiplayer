using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Shop;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Shop;

[PacketHandler((byte)PacketType.ShopRestock)]
internal sealed class ShopRestockHandler : BasePacketHandler<ShopRestockPacket>
{
    protected override bool Handle(ShopRestockPacket packet, IPEndPoint? _)
    {
        var set = NetworkShopManager.GetOrCreate(packet.CategoryId, packet.Seed);

        if (set == null) return true;

        HandlingPacket = true;

        try
        {
            set.ClearPurchases(packet.Seed);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}