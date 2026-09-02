using HarmonyLib;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Patches.Actor;

[HarmonyPatch(typeof(SlimeFaceAnimator), nameof(SlimeFaceAnimator.SetTrigger))]
internal static class OnSlimeFaceTrigger
{
    public static bool Prefix(SlimeFaceAnimator __instance, FaceTriggers.FaceTriggerInfo trigger)
    {
        var actor = __instance.GetComponentInParent<NetworkActor>();

        if (!actor) return true;
        if (HandlingPacket) return true;

        if (actor.LocallyOwned)
        {
            var id = actor.ActorId;

            if (id.Value != 0)
                Main.SendToAllOrServer(new SlimeFacePacket { ActorId = id, TriggerIndex = trigger.Index });

            return true;
        }
        
        return false;
    }
}