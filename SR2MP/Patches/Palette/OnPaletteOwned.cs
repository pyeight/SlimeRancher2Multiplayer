using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Ranch;
using SR2MP.Packets.Palette;

namespace SR2MP.Patches.Palette;

[HarmonyPatch(typeof(PaletteDirector), nameof(PaletteDirector.SetOwned), typeof(Il2CppMonomiPark.SlimeRancher.Ranch.Palette))]
internal static class OnPaletteOwned
{
    public static void Postfix(Il2CppMonomiPark.SlimeRancher.Ranch.Palette palette, bool __result)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;
        if (!__result || palette == null) return;

        Main.SendToAllOrServer(new PaletteUnlockPacket { ID = palette.ReferenceId });
    }
}