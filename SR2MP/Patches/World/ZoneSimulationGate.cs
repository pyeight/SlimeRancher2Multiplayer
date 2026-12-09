using HarmonyLib;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.World;

[HarmonyPatch(typeof(CellDirector), nameof(CellDirector.Awake))]
internal static class OnCellDirectorAwake
{
    public static void Postfix(CellDirector __instance) => NetworkZoneManager.Gate(__instance);
}

[HarmonyPatch(typeof(SlimeFeeder), nameof(SlimeFeeder.Awake))]
internal static class OnSlimeFeederAwake
{
    public static void Postfix(SlimeFeeder __instance) => NetworkZoneManager.Gate(__instance);
}

[HarmonyPatch(typeof(PlortCollector), nameof(PlortCollector.Awake))]
internal static class OnPlortCollectorAwake
{
    public static void Postfix(PlortCollector __instance) => NetworkZoneManager.Gate(__instance);
}