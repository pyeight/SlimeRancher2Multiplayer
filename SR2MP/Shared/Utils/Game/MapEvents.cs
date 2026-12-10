using Il2CppMonomiPark.SlimeRancher.Event;

namespace SR2MP.Shared.Utils;

/// <summary>
/// Map event helper class
/// </summary>
internal static class MapEvents
{
    private static CppCollections.Dictionary<string, EventRecordModel.Entry> Revealed(bool startOver, string key = FogRevealedKey)
    {
        var table = SceneContext.Instance.eventDirector._model.table;

        if (startOver || !table.TryGetValue(key, out var nodes))
        {
            nodes = new CppCollections.Dictionary<string, EventRecordModel.Entry>();
            table[key] = nodes;
        }

        return nodes;
    }

    /// <summary>
    /// The nodes revealed so far, by name
    /// </summary>
    internal static IEnumerable<string> RevealedNodes()
    {
        foreach (var entry in Revealed(false))
            yield return entry.Key;
    }

    /// <summary>
    /// Records one node as revealed
    /// </summary>
    internal static void Reveal(string node) => Record(Revealed(false), FogRevealedKey, node);

    /// <summary>
    /// The zones somebody has been to
    /// </summary>
    internal static IEnumerable<string> DiscoveredZones()
    {
        foreach (var entry in Revealed(false, ZoneUnlockedKey))
            yield return entry.Key;
    }

    /// <summary>
    /// Records one zone as discovered
    /// </summary>
    internal static void Discover(string zone) => Record(Revealed(false, ZoneUnlockedKey), ZoneUnlockedKey, zone);

    /// <summary>
    /// Replaces the discovered zones with specified ones
    /// </summary>
    internal static void ReplaceZones(IEnumerable<string?> zones)
    {
        var table = Revealed(true, ZoneUnlockedKey);

        foreach (var zone in zones)
        {
            if (zone != null) Record(table, ZoneUnlockedKey, zone);
        }
    }

    /// <summary>
    /// Replaces everything revealed so far with specified nodes
    /// </summary>
    internal static void ReplaceAll(IEnumerable<string?> nodes)
    {
        var table = Revealed(true);

        foreach (var node in nodes)
        {
            if (node != null) Record(table, FogRevealedKey, node);
        }
    }

    private const string TutorialCompletedKey = "tutorialCompleted";

    /// <summary>
    /// The tutorials completed in this world
    /// </summary>
    internal static IEnumerable<string> CompletedTutorials()
    {
        foreach (var entry in Revealed(false, TutorialCompletedKey))
            yield return entry.Key;
    }

    /// <summary>
    /// Replaces finished tutorials with specified ones
    /// </summary>
    internal static void ReplaceTutorials(IEnumerable<string?> tutorials)
    {
        var table = Revealed(true, TutorialCompletedKey);

        foreach (var tutorial in tutorials)
        {
            if (tutorial != null) Record(table, TutorialCompletedKey, tutorial);
        }
    }

    private static void Record(CppCollections.Dictionary<string, EventRecordModel.Entry> table, string key, string node)
    {
        table[node] = new EventRecordModel.Entry
        {
            dataKey = node,
            eventKey = key,
            count = 1,
            createdRealTime = 0,
            createdGameTime = 0,
            updatedRealTime = 0,
            updatedGameTime = 0
        };
    }
}