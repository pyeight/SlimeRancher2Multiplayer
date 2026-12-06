using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Shop.Runtime;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Shop;

[HarmonyPatch(typeof(ShopRuntimeRuleSetGroup), nameof(ShopRuntimeRuleSetGroup.GetRandomSeed))]
internal static class OnShopStockSeed
{
    public static void Postfix(ref int __result)
    {
        if (!Main.Client.IsConnected || NetworkShopManager.HostSeedBase is not { } host) return;
        
        __result ^= NetworkShopManager.OwnSeedBase ^ host;
    }
}