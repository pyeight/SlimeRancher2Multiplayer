using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.UI.Pause.Model;
using Il2CppMonomiPark.SlimeRancher.UI.Pause;
using SR2MP.Components.UI.Native;

namespace SR2MP.Patches.UI;

[HarmonyPatch(typeof(PauseMenuButton), nameof(PauseMenuButton.BindItem))]
internal static class OnPauseEntryBound
{
    public static void Postfix(PauseMenuButton __instance, IMenuLabelItem data)
        => MultiplayerMenuButtons.Decorate(__instance, data);
}