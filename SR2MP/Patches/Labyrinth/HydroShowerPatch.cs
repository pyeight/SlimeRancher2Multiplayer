using HarmonyLib;
using SR2MP.Components.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Labyrinth;

[HarmonyPatch(typeof(SlimeActivatedHydroShower), nameof(SlimeActivatedHydroShower.MaybeAddToSpecificSlot), typeof(Identifiable), typeof(int), typeof(bool))]
internal static class OnHydroShowerDeposit
{
    public static bool Prefix(Identifiable identifiable, ref bool __result)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;
        if (HandlingPacket || !identifiable) return true;

        var actor = identifiable.GetComponent<NetworkActor>();

        if (!actor || actor.LocallyOwned) return true;

        __result = false;
        return false;
    }

    public static void Postfix(SlimeActivatedHydroShower __instance, Identifiable identifiable, bool __result)
    {
        if (!__result || HandlingPacket) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        NetworkHydroShowerManager.Broadcast(__instance, identifiable.identType, __instance._depositedSlimeAmount == 0);
    }
}