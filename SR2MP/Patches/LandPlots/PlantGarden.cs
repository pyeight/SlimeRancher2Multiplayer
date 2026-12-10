using HarmonyLib;
using SR2MP.Components.LandPlots;
using SR2MP.Packets.LandPlots;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.LandPlots;

[HarmonyPatch(declaringType: typeof(GardenCatcher), methodName: nameof(GardenCatcher.Plant))]
internal static class PlantGarden
{
    public static void Postfix(GardenCatcher __instance, IdentifiableType cropId, GameObject __result)
    {
        if (HandlingPacket) return;

        var plot = __instance.GetComponentInParent<LandPlotLocation>();

        Main.SendToAllOrServer(new GardenPlantPacket
        {
            ID = plot._id,
            ActorType = NetworkActorManager.GetPersistentID(cropId)
        });

        if (__result) __result.GetComponent<NetworkGarden>()?.ClaimOnReady();
    }
}