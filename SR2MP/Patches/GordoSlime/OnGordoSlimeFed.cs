using HarmonyLib;
using SR2MP.Packets.FX;
using SR2MP.Packets.GordoSlime;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.GordoSlime;

[HarmonyPatch(declaringType: typeof(GordoEat), methodName: nameof(GordoEat.DoEat))]
internal static class OnGordoSlimeFed
{
    public static void Prefix(GordoEat __instance, GameObject obj, out bool __state)
        => __state = NetworkGordoSlimeManager.IsFavouriteFood(__instance, obj);

    public static void Postfix(GordoEat __instance, bool __state)
    {
        var model = __instance.GordoModel;
        var gordoId = __instance.Id;

        Main.SendToAllOrServer(new GordoSlimeFeedPacket
        {
            ID = gordoId,
            Favourite = __state,
            NewFoodCount = model.GordoEatenCount,
            RequiredFoodCount = model.targetCount,
            GordoSlimeType = NetworkActorManager.GetPersistentID(model.identifiableType)
        });

        Main.SendToAllOrServer(new WorldFXPacket
        {
            FX = WorldFXType.GordoFoodEatenSound,
            Position = __instance.transform.position
        });
    }
}