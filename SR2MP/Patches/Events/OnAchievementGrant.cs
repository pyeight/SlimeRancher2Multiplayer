using HarmonyLib;

namespace SR2MP.Patches.Events;

[HarmonyPatch(typeof(MetaGameDirector), nameof(MetaGameDirector.Grant), typeof(MetaGameDirector.Achievement), typeof(int))]
internal static class OnAchievementGrant
{
    public static bool Prefix() => !Main.DisableAchievements;
}

[HarmonyPatch(typeof(MetaGameDirector), nameof(MetaGameDirector.Grant), typeof(MetaGameDirector.AchievementData), typeof(int))]
internal static class OnAchievementDataGrant
{
    public static bool Prefix() => !Main.DisableAchievements;
}
