using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Pedia;
using SR2MP.Packets.Pedia;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Pedia;

[HarmonyPatch(typeof(PediaDirector), nameof(PediaDirector.ShowPopupIfUnlocked))]
internal static class OnPediaPopupShown
{
    public static void Postfix(PediaEntry entry)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;

        var id = NetworkPediaManager.GetPersistenceId(entry);

        if (id == null) return;

        Main.SendToAllOrServer(new PediaUnlockPacket
        {
            ID = id,
            Popup = true
        });
    }
}
