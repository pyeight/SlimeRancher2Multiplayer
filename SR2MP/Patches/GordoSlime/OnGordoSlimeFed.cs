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
        var packet = new GordoSlimeFeedPacket
        {
            ID = __instance.Id,
            NewFoodCount = __instance.GordoModel.GordoEatenCount,
            RequiredFoodCount = __instance.GordoModel.targetCount,
            GordoSlimeType = NetworkActorManager.GetPersistentID(__instance.GordoModel.identifiableType),
            Favourite = __state
        };
        Main.SendToAllOrServer(packet);

        var soundPacket = new WorldFXPacket
        {
            Position = __instance.transform.position,
            FX = WorldFXType.GordoFoodEatenSound
        };
        Main.SendToAllOrServer(soundPacket);
    }
}