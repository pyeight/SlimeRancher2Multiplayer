using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Player;
using SR2MP.Packets.Ammo;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Ammo
{
    [HarmonyPatch(declaringType: typeof(AmmoSlotManager), methodName: nameof(AmmoSlotManager.MaybeAddToSpecificSlot),
        argumentTypes: new[] { typeof(AmmoSlot.AmmoMetadata), typeof(int), typeof(int), typeof(bool) })]
    internal static class OnAmmoAddToSlot
    {
        public static void Postfix(ref bool __result, AmmoSlot.AmmoMetadata metadata, int slotIdx, int count,
            AmmoSlotManager __instance)
        {
            if ((!Main.Client.IsConnected && !Main.Server.IsRunning) || HandlingPacket) return;

            if (OnSiloStorageAddResource.isDroneResource) return;

            if (!__result)
                return;

            var typeId = NetworkActorManager.GetPersistentID(metadata.Id);

            var packet = new AmmoAddToSlotPacket()
            {
                SlotIndex = slotIdx,
                Identifiable = typeId,
                Count = count,
                ID = __instance.GetPlotID()
            };

            if (packet.ID == null) return;

            Main.SendToAllOrServer(packet);
        }
    }
}