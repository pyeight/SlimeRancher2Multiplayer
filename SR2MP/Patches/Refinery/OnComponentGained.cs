using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Player;
using Il2CppMonomiPark.SlimeRancher.Player.Component;
using SR2MP.Packets.Upgrade;
using SR2MP.Shared.Session;

namespace SR2MP.Patches.Refinery;

[HarmonyPatch(typeof(UpgradeComponentsModel), nameof(UpgradeComponentsModel.GainComponent))]
internal static class OnComponentGained
{
    public static void Postfix(UpgradeComponentsModel __instance, UpgradeComponent upgradeComponent, bool __result)
    {
        if (HandlingPacket || !__result || SessionSettings.SeparateUpgrades) return;

        var packet = new UpgradeComponentPacket
        {
            ComponentId = upgradeComponent._referenceId,
            Count = 1
        };

        Main.SendToAllOrServer(packet);
    }
}
