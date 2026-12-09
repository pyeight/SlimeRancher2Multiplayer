using Il2CppMonomiPark.SlimeRancher.Weather;
using Il2CppMonomiPark.SlimeRancher.World;
using SR2MP.Packets.Utils;
using SR2MP.Packets.World;

namespace SR2MP.Server.Managers;

internal static class WeatherUpdateHelper
{
    private static bool lookupInitialized;
    private static int lookupAttempts;
    private static readonly Dictionary<string, WeatherPatternDefinition> WeatherPatternsFromStateNames = new();
    private static readonly Dictionary<ZoneDefinition, Dictionary<string, WeatherPatternDefinition>> WeatherPatternsByZone = new();

    private static void CreateWeatherPatternLookup(WeatherRegistry registry)
    {
        if (registry == null)
        {
            SrLogger.LogError("WeatherRegistry is null in InitializeWeatherPatternLookup");
            return;
        }

        var skipped = false;

        try
        {
            WeatherPatternsFromStateNames.Clear();
            WeatherPatternsByZone.Clear();

            if (registry.ZoneConfigList == null)
            {
                SrLogger.LogError("WeatherRegistry.ZoneConfigList is null");
                return;
            }

            foreach (var config in registry.ZoneConfigList)
            {
                if (!config || !config.Zone || config.Patterns is null)
                {
                    SrLogger.LogPacketSize("Skipping null weather config or patterns");
                    skipped = true;
                    continue;
                }

                var zonePatternMap = new Dictionary<string, WeatherPatternDefinition>();

                foreach (var pattern in config.Patterns)
                {
                    if (!pattern)
                    {
                        SrLogger.LogPacketSize($"Skipping a null pattern in zone {config.Zone.name}");
                        skipped = true;
                        continue;
                    }

                    var asked = pattern.DEBUG_GetAllStates();

                    if (pattern._stateList is null && asked != null)
                    {
                        var steps = asked.GetEnumerator().Cast<Il2CppSystem.Collections.IEnumerator>();

                        while (steps.MoveNext()) { }
                    }

                    if (pattern._stateList is null)
                    {
                        SrLogger.LogPacketSize($"Skipping a pattern with no states in zone {config.Zone.name}");
                        skipped = true;
                        continue;
                    }

                    foreach (var state in pattern._stateList)
                    {
                        if (!state || state.name is not { Length: > 0 })
                        {
                            SrLogger.LogPacketSize($"Skipping null state or state name in pattern {pattern.name}");
                            continue;
                        }

                        zonePatternMap[state.name] = pattern;
                        WeatherPatternsFromStateNames.TryAdd(state.name, pattern);
                    }
                }

                WeatherPatternsByZone[config.Zone] = zonePatternMap;
            }

            lookupInitialized = !skipped || ++lookupAttempts >= 3;
            SrLogger.LogPacketSize($"Weather pattern lookup built with {WeatherPatternsFromStateNames.Count} states (initialized: {lookupInitialized})");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error in InitializeWeatherPatternLookup: {ex}");
            lookupInitialized = false;
        }
    }

    public static void EnsureLookupInitialized()
    {
        if (lookupInitialized)
            return;

        try
        {
            var weather = SceneContext.Instance.WeatherRegistry;

            if (!weather)
            {
                SrLogger.LogError("Could not find WeatherRegistry in scene");
                return;
            }

            CreateWeatherPatternLookup(weather);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error in EnsureLookupInitialized: {ex}");
        }
    }

    public static WeatherPatternDefinition GetPatternForZoneAndState(
        ZoneDefinition? zone,
        string stateName)
    {
        EnsureLookupInitialized();

        if (!lookupInitialized)
        {
            SrLogger.LogWarning("Weather pattern lookup not initialized");
            return null!;
        }

        if (zone == null)
        {
            SrLogger.LogPacketSize($"Invalid zone: state={stateName}");
            return null!;
        }

        if (string.IsNullOrEmpty(stateName))
        {
            SrLogger.LogPacketSize($"Invalid state name: zone={zone.name}, state={stateName}");
            return null!;
        }

        if (WeatherPatternsByZone.TryGetValue(zone, out var zoneMap))
        {
            if (zoneMap.TryGetValue(stateName, out var pattern))
            {
                return pattern;
            }
        }

        if (WeatherPatternsFromStateNames.TryGetValue(stateName, out var fallbackPattern))
        {
            SrLogger.LogWarning(
                $"Using fallback pattern for {zone.name} / {stateName}: {fallbackPattern.name}"
            );
            return fallbackPattern;
        }

        SrLogger.LogPacketSize(
            $"No pattern found for zone {zone.name} / state {stateName}"
        );

        return null!;
    }

    public static void PublishWeather()
    {
        if (!Main.Server.IsRunning)
            return;

        try
        {
            var currentRegistry = SceneContext.Instance.WeatherRegistry;

            if (!currentRegistry)
            {
                SrLogger.LogError("Could not find WeatherRegistry!");
                return;
            }

            if (currentRegistry._model == null)
            {
                SrLogger.LogError("Could not find WeatherRegistry._model!");
                return;
            }

            var packet = WeatherPacket.CreateFromModel(currentRegistry._model, PacketType.WeatherUpdate);
            Main.Server.SendToAll(packet);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error in PublishWeather: {ex}");
        }
    }
}