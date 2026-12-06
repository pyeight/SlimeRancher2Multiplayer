namespace SR2MP.Shared.Voice;

internal static class VoiceFormat
{
    internal const int SampleRate = 24000;
    internal const int FrameSamples = 960;

    /// <summary>
    /// The most bytes a coded frame may take
    /// </summary>
    internal const int MaxEncodedBytes = 400;

    internal const int FrameMilliseconds = FrameSamples * 1000 / SampleRate;

    internal const int RingFrames = 50;
    internal const int RingSamples = FrameSamples * RingFrames;

    internal const int PrimeFrames = 3;
    internal const int MaxLeadFrames = 12;

    internal const float SilenceSeconds = 0.25f;
}