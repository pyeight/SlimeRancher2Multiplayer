using Il2CppMonomiPark.SlimeRancher.SceneManagement;

namespace SR2MP.Shared.Managers;

internal static class NetworkSceneManager
{
    private static readonly Dictionary<int, SceneGroup> AllSceneGroups = new();

    internal static void BuildTables(GameContext context)
    {
        AllSceneGroups.Clear();

        var table = context.AutoSaveDirector._saveReferenceTranslation._sceneGroupTranslation;
        var idOf = table.InstanceLookupTable._reverseIndex;

        foreach (var entry in table.RawLookupDictionary)
            AllSceneGroups.Add(idOf[entry.Key], entry.Value);
    }

    /// <summary>
    /// The scene group an id stands for
    /// </summary>
    public static SceneGroup GetSceneGroup(int sceneGroupId)
    {
        if (AllSceneGroups.TryGetValue(sceneGroupId, out var known))
            return known;

        BuildTables(GameContext.Instance);

        return AllSceneGroups[sceneGroupId];
    }

    public static IEnumerable<KeyValuePair<int, SceneGroup>> GetAllSceneGroups() => AllSceneGroups;

    /// <summary>
    /// Whether a scene group is the one currently loaded
    /// </summary>
    public static bool IsSceneGroupLoaded(SceneGroup? sceneGroup)
    {
        if (sceneGroup == null)
            return true;

        try
        {
            var current = SystemContext.Instance?.SceneLoader?.CurrentSceneGroup;
            if (current == null)
                return true;

            var currentId = PersistentIdOf(current);
            var targetId = PersistentIdOf(sceneGroup);

            if (currentId < 0 || targetId < 0)
                return true;

            return currentId == targetId;
        }
        catch (Exception)
        {
            return true;
        }
    }

    /// <summary>
    /// Whether this machine runs a scene grop
    /// </summary>
    internal static bool RunsSceneGroup(SceneGroup sceneGroup)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;

        var group = PersistentIdOf(sceneGroup);

        if (group < 0) return true;

        foreach (var player in PlayerManager.GetAllPlayers())
        {
            if (player.PlayerId == LocalID || player.SceneGroup != group) continue;

            if (string.CompareOrdinal(player.PlayerId, LocalID) < 0) return false;
        }

        return true;
    }

    /// <summary>
    /// Whether this machine runs the scene group it is in
    /// </summary>
    internal static bool RunsCurrentSceneGroup()
        => SystemContext.Instance?.SceneLoader?.CurrentSceneGroup is not { } current || RunsSceneGroup(current);

    /// <summary>
    /// Resolves a scene group's save persistence id.
    /// </summary>
    /// <returns>The persistence id, or -1 for scene groups outside the translation table (menu, error handling).</returns>
    public static int PersistentIdOf(SceneGroup sceneGroup)
    {
        try
        {
            return GameContext.Instance.AutoSaveDirector._saveReferenceTranslation.GetPersistenceId(sceneGroup);
        }
        catch (Exception)
        {
            return -1;
        }
    }
}