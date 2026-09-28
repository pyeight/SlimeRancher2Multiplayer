using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.LandPlots;

[HarmonyPatch(typeof(GameModel), nameof(GameModel.RegisterLandPlot))]
internal static class OnLandPlotRegistered
{
    public static void Postfix(string plotId, GameObject plotLocObj)
        => NetworkLandPlotManager.ApplyPendingState(plotId);
}