using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DynamicDecals;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Patches.Slime;

[HarmonyPatch(typeof(SplatSpawner), nameof(SplatSpawner.ProcessCollisionEnter))]
internal static class OnSlimeSplat
{
    public static bool Prefix(SplatSpawner __instance)
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return true;

        var actor = __instance.GetComponentInParent<NetworkActor>();

        return !actor || actor.LocallyOwned;
    }
}

internal static class SlimeSplats
{
    internal static NetworkActor? Source;

    internal static bool Sending(out NetworkActor actor)
    {
        actor = Source!;

        return !HandlingPacket && actor != null && actor.ActorId.Value != 0;
    }
}

[HarmonyPatch(typeof(FXDirector), nameof(FXDirector.SpawnSplat))]
internal static class OnSlimeSplatFX
{
    public static void Prefix(SlimeAudio slimeAudio)
    {
        var actor = slimeAudio ? SlimeWorldEvents.SlimeOf(slimeAudio) : null;

        SlimeSplats.Source = actor != null && actor.LocallyOwned ? actor : null;
    }

    public static void Finalizer() => SlimeSplats.Source = null;
}

[HarmonyPatch(typeof(DynamicDecalManager), nameof(DynamicDecalManager.SpawnSplatDecal))]
internal static class OnSplatDecal
{
    public static void Prefix(DynamicDecalManager.SplatType splatType, Vector3 position, float baseScale, Vector3 velocity,
        Vector3 hitNormal, Color color, float life)
    {
        if (!SlimeSplats.Sending(out var actor)) return;

        Main.SendToAllOrServer(new SlimeSplatPacket
        {
            ActorId = actor.ActorId,
            What = SlimeSplatPacket.Kind.Decal,
            SplatType = (byte)splatType,
            Position = position,
            BaseScale = baseScale,
            Velocity = velocity,
            Normal = hitNormal,
            Color = color,
            Life = life
        });
    }
}

[HarmonyPatch(typeof(DynamicDecalManager), nameof(DynamicDecalManager.SpawnSplatFXParticles))]
internal static class OnSplatParticles
{
    public static void Prefix(Vector3 position, DynamicDecalManager.SplatType splatType)
    {
        if (!SlimeSplats.Sending(out var actor)) return;

        Main.SendToAllOrServer(new SlimeSplatPacket
        {
            ActorId = actor.ActorId,
            What = SlimeSplatPacket.Kind.Particles,
            SplatType = (byte)splatType,
            Position = position
        });
    }
}