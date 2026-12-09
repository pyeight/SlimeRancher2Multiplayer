using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Weather;
using SR2MP.Server.Managers;

namespace SR2MP.Patches.Weather;

[HarmonyPatch(declaringType: typeof(WeatherDirector), methodName: nameof(WeatherDirector.StopState))]
[HarmonyPatch(declaringType: typeof(WeatherDirector), methodName: nameof(WeatherDirector.RunState))]
internal static class WeatherDirectorStatePatches
{
    public static bool Prefix()
    {
        WeatherUpdateHelper.EnsureLookupInitialized();

        var isGuest = Main.Client.IsConnected && !Main.Server.IsRunning;

        return !isGuest || HandlingPacket;
    }

    public static void Postfix()
    {
        var hostChangedIt = Main.Server.IsRunning && !HandlingPacket;

        if (hostChangedIt) WeatherUpdateHelper.PublishWeather();
    }
}