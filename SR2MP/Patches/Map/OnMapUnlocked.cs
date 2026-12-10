using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.UI.Map;
using SR2MP.Packets.World;

namespace SR2MP.Patches.Map;

[HarmonyPatch(declaringType: typeof(MapNodeActivator), methodName: nameof(MapNodeActivator.Activate))]
internal static class OnMapUnlocked
{
    public static void Postfix(MapNodeActivator __instance)
        => Main.SendToAllOrServer(new MapUnlockPacket { NodeID = __instance._fogRevealEvent.DataKey });
}