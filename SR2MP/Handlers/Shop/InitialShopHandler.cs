using System.Net;
using Il2CppMonomiPark.SlimeRancher.Economy;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Shop;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Shop;

[PacketHandler((byte)PacketType.InitialShop, HandlerType.Client)]
internal sealed class InitialShopHandler : BasePacketHandler<InitialShopPacket>
{
    protected override bool Handle(InitialShopPacket packet, IPEndPoint? _)
    {
        HandlingPacket = true;

        try
        {
            NetworkShopManager.FollowHostSeed(packet.SeedBase);

            foreach (var category in packet.Categories)
            {
                var set = NetworkShopManager.GetOrCreate(category.Id, category.Seed);

                if (set == null) continue;

                set.ClearPurchases(category.Seed);

                foreach (var (item, unlock, count) in category.Purchases)
                    NetworkShopManager.AddPurchase(set, item, (AcquireGadgetType)unlock, count);
            }
        }
        finally
        {
            HandlingPacket = false;
        }

        return false;
    }
}