using SR2MP.Components.Voice;
using SR2MP.Shared.Voice;

namespace SR2MP.Shared.Managers;

internal static class VoiceManager
{
    private static readonly Dictionary<string, VoiceMouth> Mouths = new(StringComparer.Ordinal);

    internal static void Deliver(string senderId, VoiceFrame frame)
    {
        if (string.IsNullOrEmpty(senderId)) return;
        if (string.Equals(senderId, LocalID, StringComparison.Ordinal)) return;
        if (!Main.VoiceEnabled || VoiceSettings.IsMuted(senderId)) return;

        MouthFor(senderId)?.Push(frame);
    }

    internal static bool IsSpeaking(string playerId) =>
        Mouths.TryGetValue(playerId, out var mouth) && mouth != null && mouth.Speaking;

    internal static void Forget(string playerId)
    {
        if (!Mouths.Remove(playerId, out var mouth)) return;

        if (mouth != null) Object.Destroy(mouth);
    }

    internal static void Clear()
    {
        foreach (var mouth in Mouths.Values)
            if (mouth != null) Object.Destroy(mouth);

        Mouths.Clear();
    }

    private static VoiceMouth? MouthFor(string playerId)
    {
        if (Mouths.TryGetValue(playerId, out var existing) && existing != null)
            return existing;

        if (!PlayerObjects.TryGetValue(playerId, out var player) || player == null)
            return null;

        var mouth = player.GetComponent<VoiceMouth>();

        if (mouth == null) mouth = player.AddComponent<VoiceMouth>();

        mouth.PlayerId = playerId;
        Mouths[playerId] = mouth;

        return mouth;
    }
}