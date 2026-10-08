using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Pedia;
using SR2MP.Shared.Managers;
using SR2MP.Packets.Pedia;

namespace SR2MP.Patches.Pedia;

[HarmonyPatch(typeof(PediaDirector), nameof(PediaDirector.Unlock), typeof(PediaEntry), typeof(bool))]
internal static class OnEntryUnlocked
{
    public static void Prefix(PediaDirector __instance, PediaEntry entry, ref bool showPopup)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (!showPopup || entry == null) return;
        
        if (__instance._pediaModel == null) return;

        if (__instance.IsUnlocked(entry))
            showPopup = false;
    }

    public static void Postfix(PediaEntry entry, bool showPopup)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (entry == null) return;

        var id = NetworkPediaManager.GetPersistenceId(entry);

        if (id == null) return;

        var packet = new PediaUnlockPacket
        {
            ID = id,
            Popup = showPopup
        };

        Main.SendToAllOrServer(packet);
    }
}