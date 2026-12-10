using HarmonyLib;
using SR2MP.Packets.GordoSlime;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.GordoSlime;

[HarmonyPatch(declaringType: typeof(GordoEat), methodName: nameof(GordoEat.ImmediateReachedTarget))]
internal static class OnGordoSlimeBurst
{
    public static void Prefix(GordoEat __instance)
    {
        if (HandlingPacket || NetworkGordoSlimeManager.WasPopped(__instance.Id)) return;

        NetworkGordoSlimeManager.MarkPopped(__instance.Id);

        Main.SendToAllOrServer(new GordoSlimeBurstPacket { ID = __instance.Id });
    }
}