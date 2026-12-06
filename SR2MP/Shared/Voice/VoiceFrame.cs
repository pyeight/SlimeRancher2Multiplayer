namespace SR2MP.Shared.Voice;

internal readonly struct VoiceFrame(byte[] audio, ushort sequence)
{
    internal byte[] Audio { get; } = audio;

    /// <summary>
    /// Counts up with every frame a speaker sends, so a gap in it is a frame that was lost
    /// </summary>
    internal ushort Sequence { get; } = sequence;
}