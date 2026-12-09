using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Audio;
using SR2MP.Shared.Managers;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Patches.Actor;

[HarmonyPatch(typeof(SlimeAudio), nameof(SlimeAudio.Play))]
internal static class OnSlimeAudioPlay
{
    /// <summary>
    /// Set while a behaviour is being replayed
    /// </summary>
    internal static bool Muted;

    private const float MinimumGap = 0.08f;

    private static readonly Dictionary<long, float> LastSent = new();
    private static float nextPrune;

    public static bool Prefix(SlimeAudio __instance, AudioClipDefinition cue, out SlimeSoundPacket? __state)
    {
        __state = null;

        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;
        if (Muted) return false;
        if (HandlingPacket) return true;

        var actor = __instance.GetComponentInParent<NetworkActor>();

        if (!actor) return true;

        if (!actor.LocallyOwned) return false;

        var id = actor.ActorId;
        var index = NetworkActorManager.SlimeCueIndex(__instance.SlimeSounds, cue);

        if (id.Value == 0 || index < 0) return true;

        var key = (id.Value << 8) | (uint)index;
        var now = UnityEngine.Time.unscaledTime;

        if (LastSent.TryGetValue(key, out var last) && now - last < MinimumGap) return true;

        LastSent[key] = now;
        Prune(now);

        __state = new SlimeSoundPacket { ActorId = id, Cue = (byte)index };

        OnSlimeClipPicked.Listening = true;
        OnSlimeClipPicked.Picked = OnSlimeClipPicked.NotAsked;

        return true;
    }

    public static void Postfix(SlimeSoundPacket? __state)
    {
        if (__state == null) return;

        OnSlimeClipPicked.Listening = false;

        var picked = OnSlimeClipPicked.Picked;

        if (picked == OnSlimeClipPicked.Silent) return;

        if (picked >= 0 && picked < SlimeSoundPacket.AnyClip)
            __state.Clip = (byte)picked;

        Main.SendToAllOrServer(__state);
    }

    private static void Prune(float now)
    {
        if (now < nextPrune) return;

        nextPrune = now + 30f;

        foreach (var key in LastSent.Where(pair => now - pair.Value > 5f).Select(pair => pair.Key).ToList())
            LastSent.Remove(key);
    }
}