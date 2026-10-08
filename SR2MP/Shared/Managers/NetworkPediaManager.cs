using Il2CppMonomiPark.SlimeRancher.Pedia;
using Starlight.Prism.Data.Pedia;
using Starlight.Prism.Lib;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Slimepedia Manager to better work with Prism's custom pedia entries
/// </summary>
internal static class NetworkPediaManager
{
    private const string NamePrefix = "name:";

    private static Dictionary<string, PediaEntry>? entries;

    /// <summary>
    /// Returns the Persistence ID of a Pedia Entry
    /// </summary>
    internal static string? GetPersistenceId(PediaEntry? entry)
    {
        if (entry == null) return null;

        string? id = null;

        try { id = entry.PersistenceId; }
        catch { /* silence, its invalid */ }

        if (!string.IsNullOrEmpty(id)) return id;

        return string.IsNullOrEmpty(entry.name) ? null : NamePrefix + entry.name;
    }

    /// <summary>
    /// Gets a PediaEntry out of a Persistance ID
    /// </summary>
    internal static PediaEntry? GetEntry(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        var lookup = GameContext.Instance?.AutoSaveDirector?._saveReferenceTranslation?._pediaEntryLookup;

        if (lookup != null && lookup.TryGetValue(id, out var known) && known != null) return known;

        if (GetAllEntries().TryGetValue(id, out var found)) return found;
        
        entries = null;

        return GetAllEntries().TryGetValue(id, out found) ? found : null;
    }

    private static void AddEntry(PediaEntry? entry)
    {
        var id = GetPersistenceId(entry);

        if (entry == null || id == null) return;

        entries![id] = entry;
    }

    private static Dictionary<string, PediaEntry> GetAllEntries()
    {
        if (entries != null) return entries;

        entries = new Dictionary<string, PediaEntry>(StringComparer.Ordinal);

        var director = SceneContext.Instance?.PediaDirector;
        
        // The Game's own Slimepedia entries
        if (director != null)
        {
            try
            {
                foreach (var entry in Il2CppSystem.Linq.Enumerable.ToArray(director.AllEntries()))
                    AddEntry(entry);
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"NetworkPediaManager: could not get vanilla entries: {ex.Message}");
            }
        }
        
        // Starlight's Slimepedia entries
        try
        {
            foreach (var category in Enum.GetValues<PrismPediaCategoryType>())
                foreach (var entry in category.GetPediaEntries())
                    AddEntry(entry);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"NetworkPediaManager: could not get Prism entries: {ex.Message}");
        }

        return entries;
    }
}