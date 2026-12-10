using HarmonyLib;
using SR2MP.Components.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Actor;

[HarmonyPatch(typeof(Vacuumable), nameof(Vacuumable.Capture))]
internal static class OnActorVacced
{
    public static void Prefix(Vacuumable __instance)
    {
        var networkActor = __instance.GetComponent<NetworkActor>();

        if (!networkActor || networkActor.LocallyOwned) return;

        var actorId = networkActor.ActorId;

        if (actorId.Value == 0) return;

        NetworkActorManager.ClaimOwnership(actorId);
    }
}