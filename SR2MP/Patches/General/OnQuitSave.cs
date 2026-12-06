using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Script.UI.Pause;

namespace SR2MP.Patches.General;

[HarmonyPatch(declaringType: typeof(PauseMenuDirector), methodName: nameof(PauseMenuDirector.Quit))]
internal static class OnQuitSave
{
    public static void Postfix()
    {
        if (Main.Server.IsRunning) Main.Server.Close();
        if (Main.Client.IsConnected) Main.Client.Disconnect();
    }
}