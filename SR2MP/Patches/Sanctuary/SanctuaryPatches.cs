using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.UI.Themes;
using SR2MP.Packets.Sanctuary;

namespace SR2MP.Patches.Sanctuary;

[HarmonyPatch(typeof(SanctuaryThemeInventoryModel), nameof(SanctuaryThemeInventoryModel.SetThemeOwned))]
internal static class OnSanctuaryThemeOwned
{
    public static void Postfix(ThemeDefinition themeDefinition)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (themeDefinition == null) return;

        Main.SendToAllOrServer(new SanctuaryThemeUnlockPacket { ThemeId = themeDefinition.ReferenceId });
    }
}

[HarmonyPatch(typeof(SanctuaryRoomController), nameof(SanctuaryRoomController.SetTheme))]
internal static class OnSanctuaryRoomTheme
{
    private static int before;

    public static void Prefix(SanctuaryRoomController __instance)
    {
        var current = __instance._model?.GetTheme();

        before = current == null ? 0 : current.GetInstanceID();
    }

    public static void Postfix(SanctuaryRoomController __instance, ThemeDefinition theme)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (theme == null || theme.GetInstanceID() == before) return;
        if (string.IsNullOrEmpty(__instance.Id)) return;

        Main.SendToAllOrServer(new SanctuaryRoomThemePacket { RoomId = __instance.Id, ThemeId = theme.ReferenceId });
    }
}