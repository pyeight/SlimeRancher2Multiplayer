using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Player;
using SR2MP.Packets.Ammo;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Ammo;

[HarmonyPatch(declaringType: typeof(AmmoSlotManager), methodName: nameof(AmmoSlotManager.MaybeAddToAnySlot),
    argumentTypes: new[] { typeof(AmmoSlot.AmmoMetadata), typeof(bool) })]
internal static class OnAmmoAddToAny
{
    public static void Postfix(ref bool __result, AmmoSlot.AmmoMetadata metadata, AmmoSlotManager __instance)
    {
        if ((!Main.Client.IsConnected && !Main.Server.IsRunning) || HandlingPacket) return;

        if (OnSiloStorageAddResource.isDroneResource) return;

        if (!__result)
            return;

        var typeId = NetworkActorManager.GetPersistentID(metadata.Id);
        
        var packet = new AmmoAddPacket()
        {
            Count = 1,
            Identifiable = typeId,
            ID = __instance.GetPlotID(),
        };

        if (packet.ID == null) return;

        Main.SendToAllOrServer(packet);
    }
}