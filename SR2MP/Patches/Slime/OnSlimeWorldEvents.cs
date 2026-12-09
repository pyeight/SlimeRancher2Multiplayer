using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Damage;
using Il2CppMonomiPark.SlimeRancher.Slime.Tangle;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Patches.Slime;

/// <summary>
/// The things a slime does to the world: explosions, tangle buds and crystal spikes
/// </summary>
internal static class SlimeWorldEvents
{
    /// <summary>
    /// The slime a call belongs to
    /// </summary>
    internal static NetworkActor? SlimeOf(Component? source)
    {
        if (source == null) return null;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return null;

        var actor = source.GetComponentInParent<NetworkActor>();

        return actor != null && actor.isSlime ? actor : null;
    }
}

/// <summary>
/// A slime's explosion (a boom slime, a feral slime's stomp)
/// </summary>
[HarmonyPatch(typeof(PhysicsUtil), nameof(PhysicsUtil.Explode),
    typeof(GameObject), typeof(float), typeof(float), typeof(float), typeof(float), typeof(DamageSourceDefinition), typeof(bool), typeof(bool))]
internal static class OnSlimeExplosion
{
    public static bool Prefix(GameObject source, float radius, float power, float minPlayerDamage, float maxPlayerDamage,
        DamageSourceDefinition damageSource, bool ignites, bool wakeSleepingSlimes)
    {
        if (HandlingPacket) return true;

        var actor = source ? SlimeWorldEvents.SlimeOf(source.transform) : null;

        if (actor == null) return true;

        if (!actor.LocallyOwned) return false;

        if (actor.ActorId.Value != 0)
            Main.SendToAllOrServer(new SlimeExplosionPacket
            {
                ActorId = actor.ActorId,
                Radius = radius,
                Power = power,
                MinPlayerDamage = minPlayerDamage,
                MaxPlayerDamage = maxPlayerDamage,
                Ignites = ignites,
                WakeSleepingSlimes = wakeSleepingSlimes,
                DamageSource = damageSource ? damageSource.name : string.Empty
            });

        actor.SendTimersSoon();

        return true;
    }
}

/// <summary>
/// A tangle slime growing a bud
/// </summary>
[HarmonyPatch(typeof(TangleSpawnBud), nameof(TangleSpawnBud.SpawnBudWithStalk))]
internal static class OnTangleBudSpawned
{
    public static void Postfix(TangleSpawnBud __instance, RaycastHit groundHit)
    {
        if (HandlingPacket) return;

        var actor = SlimeWorldEvents.SlimeOf(__instance);

        if (actor == null || !actor.LocallyOwned || actor.ActorId.Value == 0) return;

        Main.SendToAllOrServer(new SlimeSpawnEffectPacket
        {
            ActorId = actor.ActorId,
            What = SlimeSpawnEffectPacket.Kind.TangleBud,
            Position = groundHit.point,
            Normal = groundHit.normal
        });
    }
}

/// <summary>
/// A crystal slime creating spikes
/// </summary>
[HarmonyPatch(typeof(CrystalSlimeLaunch), nameof(CrystalSlimeLaunch.CreateSpikes), typeof(GameObject), typeof(Vector3))]
internal static class OnCrystalSpikesCreated
{
    public static void Postfix(CrystalSlimeLaunch __instance, GameObject prefab, Vector3 position)
    {
        if (HandlingPacket) return;

        var actor = SlimeWorldEvents.SlimeOf(__instance);

        if (actor == null || !actor.LocallyOwned || actor.ActorId.Value == 0) return;

        var large = prefab && __instance._launchSpawnLarge && prefab.Pointer == __instance._launchSpawnLarge.Pointer;

        Main.SendToAllOrServer(new SlimeSpawnEffectPacket
        {
            ActorId = actor.ActorId,
            What = large ? SlimeSpawnEffectPacket.Kind.CrystalSpikesLarge : SlimeSpawnEffectPacket.Kind.CrystalSpikesSmall,
            Position = position
        });
    }
}