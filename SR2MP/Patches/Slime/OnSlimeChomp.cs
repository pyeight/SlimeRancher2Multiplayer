using HarmonyLib;
using SR2MP.Components.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Slime;

[HarmonyPatch(typeof(SlimeEat), nameof(SlimeEat.MaybeChomp))]
internal static class OnSlimeChomp
{
    public static bool Prefix(SlimeEat __instance, ref bool __result) => SlimeChomps.MayChomp(__instance, ref __result);

    public static void Postfix(bool __result, GameObject obj) => SlimeChomps.Started(__result, obj);
}

[HarmonyPatch(typeof(SlimeEat), nameof(SlimeEat.MaybeSpinAndChomp))]
internal static class OnSlimeSpinAndChomp
{
    public static bool Prefix(SlimeEat __instance, ref bool __result) => SlimeChomps.MayChomp(__instance, ref __result);

    public static void Postfix(bool __result, GameObject obj) => SlimeChomps.Started(__result, obj);
}

internal static class SlimeChomps
{
    internal static bool MayChomp(SlimeEat eater, ref bool result)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;

        var slime = eater.GetComponent<NetworkActor>();

        if (slime == null || slime.LocallyOwned) return true;

        result = false;
        return false;
    }

    internal static void Started(bool chomping, GameObject food)
    {
        if (!chomping || HandlingPacket) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        NetworkActorManager.ClaimForEffect(food);
    }
}