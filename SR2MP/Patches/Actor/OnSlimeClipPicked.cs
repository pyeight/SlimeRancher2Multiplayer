using HarmonyLib;

namespace SR2MP.Patches.Actor;

[HarmonyPatch(typeof(SECTR_AudioCue), nameof(SECTR_AudioCue.GetNextClip))]
internal static class OnSlimeClipPicked
{
    /// <summary>
    /// Nothing asked for a clip
    /// </summary>
    internal const int NotAsked = -1;

    /// <summary>
    /// The cue rolled not to make a sound this time
    /// </summary>
    internal const int Silent = -2;

    internal static bool Listening;
    internal static int Picked = NotAsked;
    internal static int Forced = NotAsked;

    public static bool Prefix(SECTR_AudioCue __instance, ref SECTR_AudioCue.ClipData __result)
    {
        if (Forced < 0) return true;

        var clips = __instance.SourceCue.AudioClips;

        if (Forced >= clips.Count) return true;

        __result = clips[Forced];

        return false;
    }

    public static void Postfix(SECTR_AudioCue __instance, SECTR_AudioCue.ClipData __result)
    {
        if (!Listening) return;

        if (__result == null)
        {
            Picked = Silent;
            return;
        }

        var clips = __instance.SourceCue.AudioClips;

        for (var i = 0; i < clips.Count; i++)
        {
            if (clips[i].Pointer != __result.Pointer) continue;

            Picked = i;
            return;
        }
    }
}