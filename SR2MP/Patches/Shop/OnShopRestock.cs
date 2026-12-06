using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Shop;

namespace SR2MP.Patches.Shop;

[HarmonyPatch(typeof(ShopDataPurchaseSet), nameof(ShopDataPurchaseSet.ClearPurchases))]
internal static class OnShopRestock
{
    public static void Postfix(ShopDataPurchaseSet __instance, int newSeed)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (string.IsNullOrEmpty(__instance._categoryIdentifier)) return;

        Main.SendToAllOrServer(new ShopRestockPacket
        {
            CategoryId = __instance._categoryIdentifier,
            Seed       = newSeed
        });
    }
}