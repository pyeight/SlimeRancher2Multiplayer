using HarmonyLib;
using SR2MP.Packets.Geyser;

namespace SR2MP.Patches.Geyser;

[HarmonyPatch(declaringType: typeof(Il2Cpp.Geyser._RunGeyser_d__30), methodName: nameof(Il2Cpp.Geyser._RunGeyser_d__30.MoveNext))]
internal static class OnGeyserFire
{
    public static void Prefix(Il2Cpp.Geyser._RunGeyser_d__30 __instance)
    {
        var firstStep = __instance.__1__state == 0;

        if (!firstStep || HandlingPacket) return;

        Main.SendToAllOrServer(new GeyserTriggerPacket
        {
            Duration = __instance.duration,
            ObjectPath = __instance.__4__this.gameObject.HierarchyPath()
        });
    }
}