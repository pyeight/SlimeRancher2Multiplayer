using HarmonyLib;
using SR2MP.Shared.Utils;

namespace SR2MP.Patches.Slime.Ringtail;

[HarmonyPatch(typeof(RingtailStatue), nameof(RingtailStatue.Start))]
public static class UnstatueOnLoad
{
    public static void Postfix(RingtailStatue __instance)
    {
        if (Main.AllowRingtail) return;

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            if (!__instance) return;

            __instance.Unstatue();
        });
    }
}
