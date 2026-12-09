using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Weather;
using Il2CppMonomiPark.SlimeRancher.World;
using SR2MP.Server.Managers;

namespace SR2MP.Patches.Weather;

internal static class WeatherRegistryPatches
{
    [HarmonyPatch(declaringType: typeof(WeatherRegistry), methodName: nameof(WeatherRegistry.Update))]
    internal static class Update
    {
        public static bool Prefix() => !Main.Client.IsConnected || Main.Server.IsRunning;
    }

    [HarmonyPatch(declaringType: typeof(WeatherRegistry), methodName: nameof(WeatherRegistry.RunPatternState))]
    internal static class RunPatternState
    {
        public static bool Prefix()
        {
            WeatherUpdateHelper.EnsureLookupInitialized();
            return !Main.Client.IsConnected || Main.Server.IsRunning || HandlingPacket;
        }

        public static void Postfix()
        {
            if (Main.Server.IsRunning && !HandlingPacket)
            {
                WeatherUpdateHelper.PublishWeather();
            }
        }
    }

    [HarmonyPatch(declaringType: typeof(WeatherRegistry), methodName: nameof(WeatherRegistry.StopPatternState))]
    internal static class StopPatternState
    {
        public static bool Prefix(WeatherRegistry __instance, ZoneDefinition zone)
        {
            WeatherUpdateHelper.EnsureLookupInitialized();

            var zoneIsGone = zone is null || !zone;
            var mayChange = !Main.Client.IsConnected || Main.Server.IsRunning || HandlingPacket;

            return !zoneIsGone && mayChange;
        }

        public static void Postfix()
        {
            if (Main.Server.IsRunning && !HandlingPacket)
            {
                WeatherUpdateHelper.PublishWeather();
            }
        }
    }

    [HarmonyPatch(declaringType: typeof(WeatherRegistry), methodName: nameof(WeatherRegistry.CalculateZoneMapData))]
    internal static class CalculateZoneMapData
    {
        public static void Postfix(WeatherRegistry __instance, ZoneMapData zoneMapData, CppCollections.List<ZoneWeatherMapData> mapData)
        {
            var isGuest = Main.Client.IsConnected && !Main.Server.IsRunning;

            if (!isGuest || mapData == null || mapData.Count > 0)
                return;

            var zoneDef = zoneMapData.WeatherZone;
            if (zoneDef == null)
                return;

            if (!__instance._zones.TryGetValue(zoneDef, out var zoneWeatherData))
                return;

            var forecastList = zoneWeatherData.Forecast;
            if (forecastList == null)
                return;

            foreach (var forecast in forecastList)
            {
                if (!forecast.Started || forecast.Pattern == null || forecast.Pattern.Metadata == null)
                    continue;

                if (zoneMapData.ExcludedWeatherPatterns != null && zoneMapData.ExcludedWeatherPatterns.Contains(forecast.Pattern))
                    continue;

                var present = false;
                foreach (var existing in mapData)
                {
                    if (existing.Metadata != forecast.Pattern.Metadata)
                        continue;

                    present = true;
                    break;
                }

                if (present)
                    continue;

                var mapDataEntry = new ZoneWeatherMapData();

                mapDataEntry.Metadata = forecast.Pattern.Metadata;

                var stateDef = forecast.State.TryCast<WeatherStateDefinition>();
                mapDataEntry.MapTier = stateDef != null ? stateDef.MapTier : forecast.State.GetMapTier();

                mapData.Add(mapDataEntry);
            }
        }
    }
}