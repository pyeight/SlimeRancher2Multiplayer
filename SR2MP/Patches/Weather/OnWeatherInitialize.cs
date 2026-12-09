using HarmonyLib;
using SR2MP.Components.World;

namespace SR2MP.Patches.Weather;

[HarmonyPatch(typeof(SceneContext), nameof(SceneContext.Start))]
internal static class OnWeatherInitialize
{
    private static bool waitingForServer;

    public static void Postfix(SceneContext __instance)
    {
        if (Main.Server.IsRunning)
        {
            __instance.gameObject.GetOrAddComponent<NetworkWeather>();
            return;
        }

        if (waitingForServer) return;

        waitingForServer = true;
        Main.Server.OnServerStarted += AddWeatherWhenReady;
    }

    private static void AddWeatherWhenReady() => SceneContext.Instance.AddComponent<NetworkWeather>();
}