using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Shop;
using Il2CppMonomiPark.SlimeRancher.Shop.Runtime;
using SR2MP.Packets.Shop;

namespace SR2MP.Patches.Shop;

[HarmonyPatch(typeof(ShopDirector), nameof(ShopDirector.TrackItemPurchased))]
internal static class OnShopItemPurchased
{
    public static void Postfix(ShopDirector __instance, ShopRuntimeItem item, int count)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (item == null || count <= 0) return;

        var sets = __instance._dataModel?._shopPurchasesByCategory;

        if (sets == null) return;

        var id = item.UniqueId.Id;

        foreach (var (key, set) in sets)
        {
            if (set?._purchases == null) continue;

            foreach (var entry in set._purchases)
            {
                if (entry == null || entry._uniqueId.Id != id || entry._unlockType != item.UnlockType) continue;

                Main.SendToAllOrServer(new ShopPurchasePacket
                {
                    CategoryId = key,
                    Seed = set._seed,
                    ItemId = id,
                    UnlockType = (byte)item.UnlockType,
                    Count = count
                });

                return;
            }
        }
    }
}