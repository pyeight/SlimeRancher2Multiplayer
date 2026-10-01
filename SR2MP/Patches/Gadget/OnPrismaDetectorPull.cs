using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Labyrinth;

namespace SR2MP.Patches.Gadget;

[HarmonyPatch(typeof(PrismaDetectorGadgetModel), nameof(PrismaDetectorGadgetModel.Pull))]
internal static class OnPrismaDetectorPull
{
    public static void Prefix(PrismaDetectorGadgetModel __instance)
        => __instance._detectedDisruptionAreas ??= new CppCollections.List<DisruptionAreaDefinition>();
}