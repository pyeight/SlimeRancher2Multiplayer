using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SR2MP.Shared.Voice;
using Starlight.Storage;

namespace SR2MP.Components.Voice;

[InjectIntoIL]
internal sealed class VoiceMouth : MonoBehaviour
{
    internal string PlayerId = string.Empty;

    internal bool Speaking { get; private set; }

    private AudioSource? source;
    private AudioClip? clip;

    private static Il2CppStructArray<float>? block;
    private static Il2CppStructArray<float>? silence;
    private static readonly short[] Decoded = new short[VoiceFormat.FrameSamples];

    private int writeCursor;
    private float lastFrame;
    private bool playing;

    public void Awake()
    {
        clip = AudioClip.Create("SR2MPVoice", VoiceFormat.RingSamples, 1, VoiceFormat.SampleRate, false);

        block ??= new Il2CppStructArray<float>(VoiceFormat.FrameSamples);
        silence ??= new Il2CppStructArray<float>(VoiceFormat.FrameSamples);

        source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 3f;
        source.dopplerLevel = 0f;
        source.bypassReverbZones = true;
    }

    public void OnDestroy()
    {
        if (source != null) source.Stop();

        VoiceCodec.Forget(PlayerId);
    }

    [HideFromIl2Cpp]
    internal void Push(VoiceFrame frame)
    {
        if (source == null || clip == null || block == null || silence == null) return;

        var missing = VoiceCodec.Missing(PlayerId, frame.Sequence);

        if (missing < 0) return;

        if (!playing) Begin();

        for (var i = 0; i < missing; i++)
        {
            VoiceCodec.Conceal(PlayerId, Decoded);
            WriteFrame();
        }

        VoiceCodec.Decode(PlayerId, frame.Audio, Decoded);
        WriteFrame();

        lastFrame = UnityEngine.Time.unscaledTime;

        Speaking = true;
    }

    private void WriteFrame()
    {
        if (clip == null || block == null || silence == null) return;

        for (var i = 0; i < VoiceFormat.FrameSamples; i++)
            block[i] = Decoded[i] / 32768f;

        clip.SetData(block, writeCursor);

        var ahead = (writeCursor + VoiceFormat.FrameSamples) % VoiceFormat.RingSamples;

        clip.SetData(silence, ahead);

        writeCursor = ahead;
    }

    public void Update()
    {
        if (source == null) return;

        if (playing && UnityEngine.Time.unscaledTime - lastFrame > VoiceFormat.SilenceSeconds)
            Stop();

        if (!playing) return;

        Retune();

        var mix = VoiceSettings.MixFor(PlayerId);

        source.volume = mix;
        source.mute = mix <= 0f;
        source.spatialBlend = VoiceSettings.Proximity ? 1f : 0f;
        source.maxDistance = Main.VoiceRange;
    }

    private void Retune()
    {
        if (source == null) return;

        var lead = ((writeCursor - source.timeSamples) + VoiceFormat.RingSamples) % VoiceFormat.RingSamples;

        if (lead >= VoiceFormat.FrameSamples && lead <= VoiceFormat.MaxLeadFrames * VoiceFormat.FrameSamples)
            return;

        writeCursor = Align(source.timeSamples + (VoiceFormat.PrimeFrames * VoiceFormat.FrameSamples));
    }

    private void Begin()
    {
        if (source == null || clip == null) return;

        Clear();

        writeCursor = 0;
        playing = true;

        source.timeSamples = 0;
        source.Play();

        writeCursor = Align(VoiceFormat.PrimeFrames * VoiceFormat.FrameSamples);
    }

    private void Stop()
    {
        playing = false;
        Speaking = false;

        if (source != null) source.Stop();

        Clear();
    }

    private void Clear()
    {
        if (clip == null || silence == null) return;

        for (var i = 0; i < VoiceFormat.RingFrames; i++)
            clip.SetData(silence, i * VoiceFormat.FrameSamples);
    }

    private static int Align(int sample)
    {
        var wrapped = ((sample % VoiceFormat.RingSamples) + VoiceFormat.RingSamples) % VoiceFormat.RingSamples;

        return wrapped - (wrapped % VoiceFormat.FrameSamples);
    }
}