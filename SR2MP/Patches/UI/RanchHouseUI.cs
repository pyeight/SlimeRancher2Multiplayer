using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.UI;

namespace SR2MP.Patches.UI;

[HarmonyPatch(typeof(RanchHouseUI), nameof(RanchHouseUI.Awake))]
internal static class OnRanchHouseUIOpen
{
    public static void Postfix() => IsInRanchHouse = true;
}

[HarmonyPatch(typeof(RanchHouseUI), nameof(RanchHouseUI.OnDestroy))]
internal static class OnRanchHouseUIClose
{
    public static void Postfix() => IsInRanchHouse = false;
}