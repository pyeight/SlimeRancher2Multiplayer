using Concentus;
using Concentus.Enums;

namespace SR2MP.Shared.Voice;

internal static class VoiceCodec
{
    private const int Bitrate = 40000;
    private const int Complexity = 6;

    private const int MaxConcealed = 3;

    private static IOpusEncoder? encoder;

    private sealed class Listener
    {
        public IOpusDecoder Decoder = OpusCodecFactory.CreateDecoder(VoiceFormat.SampleRate, 1);
        public bool Started;
        public ushort Last;
    }

    private static readonly Dictionary<string, Listener> Listeners = new(StringComparer.Ordinal);

    /// <summary>
    /// Starts again from silence, for a microphone that has just been opened
    /// </summary>
    internal static void Reset()
    {
        if (encoder == null)
        {
            encoder = OpusCodecFactory.CreateEncoder(VoiceFormat.SampleRate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
            encoder.Bitrate = Bitrate;
            encoder.Complexity = Complexity;
            encoder.UseVBR = true;
            encoder.SignalType = OpusSignal.OPUS_SIGNAL_VOICE;
            encoder.UseInbandFEC = false;
        }

        encoder.ResetState();
    }

    /// <summary>
    /// Codes one frame of <see cref="VoiceFormat.FrameSamples"/> samples
    /// </summary>
    /// <returns> The bytes to send </returns>
    internal static byte[] Encode(ReadOnlySpan<short> samples)
    {
        if (encoder == null) Reset();

        Span<byte> buffer = stackalloc byte[VoiceFormat.MaxEncodedBytes];

        var length = encoder!.Encode(samples, VoiceFormat.FrameSamples, buffer, buffer.Length);

        return buffer[..Math.Max(0, length)].ToArray();
    }

    /// <summary>
    /// How many frames of this speaker were lost before this one, -1 for a late or repeated frame
    /// </summary>
    internal static int Missing(string speaker, ushort sequence)
    {
        var listener = ListenerFor(speaker);

        if (!listener.Started)
        {
            listener.Started = true;
            listener.Last = sequence;

            return 0;
        }

        var gap = (ushort)(sequence - listener.Last);

        if (gap == 0 || gap > ushort.MaxValue / 2) return -1;

        listener.Last = sequence;

        return Math.Min(gap - 1, MaxConcealed);
    }

    /// <summary>
    /// Decodes a frame
    /// </summary>
    internal static void Decode(string speaker, byte[] audio, Span<short> samples)
    {
        try
        {
            ListenerFor(speaker).Decoder.Decode(audio, samples, VoiceFormat.FrameSamples, false);
        }
        catch (Exception)
        {
            samples.Clear();
        }
    }

    /// <summary>
    /// Makes up the frame that never arrived from what came before it
    /// </summary>
    internal static void Conceal(string speaker, Span<short> samples)
    {
        try
        {
            ListenerFor(speaker).Decoder.Decode(ReadOnlySpan<byte>.Empty, samples, VoiceFormat.FrameSamples, false);
        }
        catch (Exception)
        {
            samples.Clear();
        }
    }

    /// <summary>
    /// Lets go of what was kept for a speaker, who has left or been muted
    /// </summary>
    internal static void Forget(string speaker) => Listeners.Remove(speaker);

    private static Listener ListenerFor(string speaker)
    {
        if (!Listeners.TryGetValue(speaker, out var listener))
        {
            listener = new Listener();
            Listeners[speaker] = listener;
        }

        return listener;
    }
}