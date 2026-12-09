using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Weather;
using Il2CppMonomiPark.SlimeRancher.World;
using Il2CppMonomiPark.SlimeRancher.UI.Map;
using SR2MP.Packets.World;
using SR2MP.Server.Managers;

namespace SR2MP.Client.Managers;

internal static class NetworkWeatherManager
{
    public static WeatherRegistry Registry => SceneContext.Instance.WeatherRegistry;

    public static WeatherDirector Director
        => director ? director : director = Resources.FindObjectsOfTypeAll<WeatherDirector>().FirstOrDefault()!;

    public static LightningStrike Lightning
    {
        get
        {
            if (!lightning)
            {
                lightning = Resources.FindObjectsOfTypeAll<LightningStrike>().First(x => x.BlastPower < 2749f);
            }

            return lightning;
        }
    }

    private static WeatherDirector? director;
    private static LightningStrike lightning;

    public static readonly Dictionary<int, WeatherStateDefinition> WeatherStates = new();

    private static void Initialize()
    {
        var translation = GameContext.Instance.AutoSaveDirector._saveReferenceTranslation;

        foreach (var entry in translation._weatherStateTranslation.RawLookupDictionary)
        {
            var definition = entry.value.TryCast<WeatherStateDefinition>()!;

            WeatherStates.Add(translation.GetPersistenceId(entry.value), definition);
        }
    }

    public static void CheckInitialized()
    {
        if (WeatherStates.Count == 0)
            Initialize();
    }

    public static int PersistentIdOf(WeatherStateDefinition state)
    {
        var translation = GameContext.Instance.AutoSaveDirector._saveReferenceTranslation;

        return translation.GetPersistenceId(state.Cast<IWeatherState>());
    }

    internal static void Apply(WeatherPacket packet, bool immediate)
    {
        if (SceneContext.Instance.WeatherRegistry == null)
        {
            SrLogger.LogDebug("NetworkWeatherManager.Apply: WeatherRegistry not ready, dropping packet");
            return;
        }

        if (!Director)
        {
            SrLogger.LogDebug("NetworkWeatherManager.Apply: WeatherDirector not ready");
            return;
        }
        
        WeatherUpdateHelper.EnsureLookupInitialized();
        HandlingPacket = true;

        try
        {

            var zoneKeys = new List<ZoneDefinition>();
            foreach (var zone in Registry._zones)
                zoneKeys.Add(zone.Key);

            foreach (var zoneKey in zoneKeys)
            {
                if (zoneKey == null || string.IsNullOrEmpty(zoneKey.name))
                    continue;

                if (!packet.Zones.TryGetValue(zoneKey.name, out var data))
                    continue;

                var zone = Registry._zones[zoneKey];

                var forecastCopy = new List<WeatherModel.ForecastEntry>();
                foreach (var forecast in zone.Forecast)
                    forecastCopy.Add(forecast);

                foreach (var forecast in forecastCopy)
                {
                    if (forecast.State == null)
                        continue;

                    var patternInstance = Registry.GetWeatherPatternInstance(
                        zoneKey,
                        forecast.Pattern
                    );

                    if (patternInstance == null)
                    {
                        Director.StopState(
                            forecast.State.Cast<IWeatherState>(),
                            zone.Parameters
                        );
                    }
                    else
                    {
                        Registry.StopPatternState(
                            zoneKey,
                            patternInstance,
                            forecast.State
                        );
                    }
                }

                zone.Forecast.Clear();
                zone.Parameters.WindDirection = data.WindSpeed;

                foreach (var forecast in data.WeatherForecasts)
                {
                    var pattern = WeatherUpdateHelper.GetPatternForZoneAndState(zoneKey, forecast.State.name);

                    zone.Forecast.Add(new WeatherModel.ForecastEntry
                    {
                        State = forecast.State.Cast<IWeatherState>(),
                        Pattern = pattern,
                        Started = forecast.WeatherStarted,
                        StartTime = forecast.StartTime,
                        EndTime = forecast.EndTime
                    });
                    
                    if (forecast.WeatherStarted && pattern != null && Registry.GetWeatherPatternInstance(zoneKey, pattern) == null)
                        Registry.InstantiateWeatherPattern(zoneKey, pattern);
                }
            }

            if (!Registry._zones.TryGetValue(Director.Zone, out var activeZone))
                return;

            var activeCopy = new List<WeatherModel.ForecastEntry>();
            foreach (var activeForecast in activeZone.Forecast)
                activeCopy.Add(activeForecast);

            foreach (var forecast in activeCopy)
            {
                var patternInstance = Registry.GetWeatherPatternInstance(
                    Director.Zone,
                    forecast.Pattern
                );

                if (patternInstance == null)
                {
                    Director.RunState(forecast.State.Cast<IWeatherState>(), activeZone.Parameters, immediate);
                }
                else
                {
                    Registry.RunPatternState(
                        Director.Zone,
                        patternInstance,
                        forecast.State,
                        immediate
                    );
                }
            }

            if (ActiveMapUI != null)
            {
                var zoomedOutUI = ActiveMapUI._zoomedOutUI;
                if (zoomedOutUI != null && zoomedOutUI._zoneMarkerUIs != null)
                {
                    foreach (var markerUI in zoomedOutUI._zoneMarkerUIs)
                    {
                        var zoneMarkerUI = markerUI.TryCast<ZoneMarkerUI>();
                        if (zoneMarkerUI != null)
                        {
                            zoneMarkerUI.SetUpWeather();
                        }
                    }
                }
            }
        }
        finally
        {
            HandlingPacket = false;
        }
    }
}