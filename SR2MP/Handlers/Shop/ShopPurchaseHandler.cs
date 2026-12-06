using System.Net;
using Il2CppMonomiPark.SlimeRancher.Economy;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Shop;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Shop;

[PacketHandler((byte)PacketType.ShopPurchase)]
internal sealed class ShopPurchaseHandler : BasePacketHandler<ShopPurchasePacket>
{
    protected override bool Handle(ShopPurchasePacket packet, IPEndPoint? _)
    {
        var set = NetworkShopManager.GetOrCreate(packet.CategoryId, packet.Seed);

        if (set == null) return true;

        HandlingPacket = true;

        try
        {
            NetworkShopManager.AddPurchase(set, packet.ItemId, (AcquireGadgetType)packet.UnlockType, packet.Count);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}