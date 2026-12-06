namespace SR2MP.Shared.Voice;

internal static class VoiceSettings
{
    internal static event Action? OnChanged;

    private static readonly HashSet<string> Muted = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, float> Volumes = new(StringComparer.Ordinal);

    private static bool proximity = true;

    internal static bool Proximity => proximity;

    internal static bool SelfMuted { get; private set; }

    internal static bool Talking { get; set; }

    internal static bool Available => Main.VoiceEnabled && (Main.Server.IsRunning || Main.Client.IsConnected);

    internal static void ApplyProximity(bool value)
    {
        if (proximity == value) return;

        proximity = value;

        Changed();
    }

    internal static void HostSetProximity(bool value)
    {
        Main.StoreConfigValue("voice_proximity", value);
        ApplyProximity(value);
    }

    internal static void AdoptHostPreference() => ApplyProximity(Main.VoiceProximity);

    internal static void ToggleSelfMute()
    {
        SelfMuted = !SelfMuted;

        Changed();
    }

    internal static bool IsMuted(string playerId) => Muted.Contains(playerId);

    internal static void ToggleMuted(string playerId)
    {
        if (!Muted.Remove(playerId))
            Muted.Add(playerId);

        Changed();
    }

    internal static float VolumeOf(string playerId) =>
        Volumes.TryGetValue(playerId, out var volume) ? volume : 1f;

    internal static void SetVolume(string playerId, float volume)
    {
        Volumes[playerId] = Math.Clamp(volume, 0f, 2f);

        Changed();
    }

    internal static float MixFor(string playerId) =>
        IsMuted(playerId) ? 0f : Main.VoiceOutputVolume * VolumeOf(playerId);

    internal static void Forget()
    {
        Muted.Clear();
        Volumes.Clear();

        Talking = false;

        Changed();
    }

    private static void Changed()
    {
        try
        {
            OnChanged?.Invoke();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"A voice settings listener threw: {ex}");
        }
    }
}