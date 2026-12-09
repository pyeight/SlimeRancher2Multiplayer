using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Components.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Slime.Gold;

[HarmonyPatch(typeof(ProducePlortsOnHit), nameof(ProducePlortsOnHit.ProducePlort))]
internal static class GoldSlimeProducePlort
{
    public static bool Prefix(ProducePlortsOnHit __instance)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;
        if (HandlingPacket) return true;

        var networkActor = __instance.GetComponent<NetworkActor>();
        if (networkActor != null && !networkActor.LocallyOwned)
            return false;

        return true;
    }
}

[HarmonyPatch(typeof(ProducePlortsOnHit), nameof(ProducePlortsOnHit.ProcessCollisionEnter))]
internal static class GoldSlimeHit
{
    public static void Prefix(ProducePlortsOnHit __instance, Collision collision)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        if (NetworkActorManager.IsLocal(collision.gameObject))
            NetworkActorManager.ClaimForEffect(__instance.gameObject);
    }
}