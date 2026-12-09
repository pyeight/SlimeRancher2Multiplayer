using System.Reflection;
using Il2CppMonomiPark.SlimeRancher.Audio;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Slime specific sound stuff
/// </summary>
internal sealed partial class NetworkActorManager
{
    private static PropertyInfo[]? slimeCues;

    private static PropertyInfo[] SlimeCues => slimeCues ??= typeof(SlimeSounds)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.Name.EndsWith("ClipDefinition", StringComparison.Ordinal) && property.GetIndexParameters().Length == 0)
        .OrderBy(property => property.Name, StringComparer.Ordinal)
        .ToArray();

    /// <summary>
    /// The number of <paramref name="cue"/> in <paramref name="sounds"/>, or -1
    /// </summary>
    internal static int SlimeCueIndex(SlimeSounds? sounds, AudioClipDefinition? cue)
    {
        if (sounds == null || cue == null) return -1;

        var all = SlimeCues;

        for (var i = 0; i < all.Length; i++)
        {
            try
            {
                if (all[i].GetValue(sounds) is AudioClipDefinition candidate && candidate.Pointer == cue.Pointer) return i;
            }
            catch (Exception)
            {
                // Some getters throw, that's just a missing cue
            }
        }

        return -1;
    }

    /// <summary>
    /// The cue with this number in <paramref name="sounds"/>, or null
    /// </summary>
    internal static AudioClipDefinition? SlimeCue(SlimeSounds? sounds, int index)
    {
        var all = SlimeCues;

        if (sounds == null || index < 0 || index >= all.Length) return null;

        try
        {
            return all[index].GetValue(sounds) as AudioClipDefinition;
        }
        catch (Exception)
        {
            return null;
        }
    }
}