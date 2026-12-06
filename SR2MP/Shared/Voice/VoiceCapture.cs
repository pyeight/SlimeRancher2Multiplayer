using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace SR2MP.Shared.Voice;

// UnityEngine.Microphone can't be used, Il2CppInterop's string marshalling into IL2CPP is broken in this build
// waveIn goes before WASAPI, under Proton winmm is the better travelled path
internal static class VoiceCapture
{
    private static IWaveIn? capture;
    private static string device = string.Empty;

    private static readonly Queue<short> Waiting = new();
    private static readonly object Lock = new();

    private static readonly short[] Samples = new short[VoiceFormat.FrameSamples];

    /// <summary>
    /// What the setting's number is worth in actual gain
    /// </summary>
    private const float GainScale = 2f;

    private static ushort sequence;
    private static float loudness;

    internal static bool Running => capture != null;

    /// <summary>
    /// What the last frame of the microphone measured, for the level meter in the menu
    /// </summary>
    internal static float Loudness => loudness;

    /// <summary>
    /// Whether the last frame actually went out
    /// </summary>
    internal static bool Transmitting { get; private set; }

    /// <summary>
    /// Set when starting has failed
    /// </summary>
    internal static bool Unavailable { get; private set; }

    internal static void Retry() => Unavailable = false;

    internal static string[] Devices()
    {
        var names = new List<string>();

        try
        {
            for (var i = 0; i < WaveInEvent.DeviceCount; i++)
                names.Add(WaveInEvent.GetCapabilities(i).ProductName);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not list microphones: {ex.Message}");
        }

        return [.. names];
    }

    internal static void Start()
    {
        if (Running || Unavailable) return;

        lock (Lock) Waiting.Clear();

        VoiceCodec.Reset();

        try
        {
            capture = Open();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Could not start the microphone: {ex}");
        }

        if (capture == null)
        {
            // Under Proton it is usually the prefixes fault
            SrLogger.LogWarning("No microphone could be opened, so voice chat is off for this session. "
                                + "On Linux, check that the game's Proton prefix is allowed to record.");

            Unavailable = true;
            return;
        }

        capture.DataAvailable += Collected;
        capture.RecordingStopped += Stopped;

        try
        {
            capture.StartRecording();

            SrLogger.LogMessage($"Voice capture started on '{device}'.");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"The microphone would not record: {ex}");

            Stop();
            Unavailable = true;
        }
    }

    internal static void Stop()
    {
        var stopping = capture;

        capture = null;

        if (stopping != null)
        {
            try
            {
                stopping.StopRecording();
                stopping.Dispose();
            }
            catch (Exception ex)
            {
                SrLogger.LogDebug($"The microphone did not stop cleanly: {ex.Message}");
            }
        }

        lock (Lock) Waiting.Clear();

        loudness = 0f;
        Transmitting = false;
    }

    /// <summary>
    /// Sends whatever whole frames have arrived since last time
    /// </summary>
    /// <param name="allowed"> False still drains the queue, a paused one would send stale audio later </param>
    internal static void Pump(bool allowed)
    {
        if (capture == null) return;

        while (Take())
            Send(allowed);
    }

    /// <summary>
    /// Moves one frame out of the queue, or says there is not one yet
    /// </summary>
    private static bool Take()
    {
        lock (Lock)
        {
            if (Waiting.Count < VoiceFormat.FrameSamples) return false;

            for (var i = 0; i < VoiceFormat.FrameSamples; i++)
                Samples[i] = Waiting.Dequeue();
        }

        return true;
    }

    private static void Send(bool allowed)
    {
        var gain = Main.VoiceInputGain * GainScale;
        var peak = 0f;

        for (var i = 0; i < VoiceFormat.FrameSamples; i++)
        {
            var value = Soften(Samples[i] * gain);
            var level = Math.Abs(value) / short.MaxValue;

            if (level > peak) peak = level;

            Samples[i] = (short)value;
        }

        loudness = peak;

        Transmitting = allowed && (!Main.VoiceOpenMic || peak >= Main.VoiceThreshold);

        if (!Transmitting) return;

        var frame = new SR2MP.Net.VoicePacket
        {
            SenderId = LocalID,
            Sequence = sequence++,
            Audio    = VoiceCodec.Encode(Samples)
        };

        if (Main.Client.IsConnected) Main.Client.SendNative(frame);
        if (Main.Server.IsRunning) Main.Server.SendNative(frame);
    }

    /// <summary>
    /// Rounds off a sample over the top instead of clipping it flat
    /// </summary>
    /// <remarks> A hard clamp leads to "crackling audio" </remarks>
    private static float Soften(float value)
    {
        const float knee = short.MaxValue * 0.75f;

        var magnitude = Math.Abs(value);

        if (magnitude <= knee) return value;

        var over = (magnitude - knee) / (short.MaxValue - knee);
        var eased = knee + ((short.MaxValue - knee) * (1f - (1f / (1f + over))));

        return value < 0f ? -eased : eased;
    }

    private static void Collected(object? sender, WaveInEventArgs e)
    {
        lock (Lock)
        {
            if (Waiting.Count > VoiceFormat.FrameSamples * VoiceFormat.RingFrames)
                Waiting.Clear();

            for (var i = 0; i + 1 < e.BytesRecorded; i += 2)
                Waiting.Enqueue((short)(e.Buffer[i] | (e.Buffer[i + 1] << 8)));
        }
    }

    private static void Stopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception == null) return;

        SrLogger.LogWarning($"The microphone stopped: {e.Exception.Message}");
    }

    /// <summary>
    /// waveIn first, then WASAPI
    /// </summary>
    private static IWaveIn? Open()
    {
        var format = new WaveFormat(VoiceFormat.SampleRate, 16, 1);
        var wanted = Main.VoiceDevice;

        try
        {
            var chosen = -1;

            for (var i = 0; i < WaveInEvent.DeviceCount; i++)
            {
                var name = WaveInEvent.GetCapabilities(i).ProductName;

                if (chosen < 0) chosen = i;

                if (string.Equals(name, wanted, StringComparison.Ordinal))
                {
                    chosen = i;
                    break;
                }
            }

            if (chosen >= 0)
            {
                device = WaveInEvent.GetCapabilities(chosen).ProductName;

                return new WaveInEvent
                {
                    DeviceNumber = chosen,
                    WaveFormat = format,
                    BufferMilliseconds = VoiceFormat.FrameMilliseconds
                };
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"waveIn would not open ({ex.Message}); trying WASAPI.");
        }

        try
        {
            using var endpoints = new MMDeviceEnumerator();

            var endpoint = endpoints.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);

            device = endpoint.FriendlyName;

            return new WasapiCapture(endpoint) { WaveFormat = format };
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"WASAPI would not open either: {ex.Message}");

            return null;
        }
    }
}