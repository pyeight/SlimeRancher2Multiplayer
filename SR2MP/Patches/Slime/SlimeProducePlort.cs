using HarmonyLib;
using SR2MP.Components.Actor;

namespace SR2MP.Patches.Slime;

[HarmonyPatch(typeof(SlimeEat), nameof(SlimeEat.Produce))]
internal static class SlimeProducePlort
{
    public static bool Prefix(SlimeEat __instance)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;
        if (HandlingPacket) return true;

        var networkActor = __instance.GetComponent<NetworkActor>();

        return networkActor?.LocallyOwned != false;
    }
}