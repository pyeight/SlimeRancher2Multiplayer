using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Damage;
using Il2CppMonomiPark.SlimeRancher.Slime.Tangle;
using SR2MP.Components.Actor;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

internal static class SlimeEventTargets
{
    private static Dictionary<string, DamageSourceDefinition>? damageSources;

    /// <summary>
    /// NetworkActor for ActorId
    /// </summary>
    internal static NetworkActor? Find(ActorId id)
    {
        if (!ActorManager.Actors.TryGetValue(id.Value, out var model)) return null;

        var actor = model.Cast<ActorModel>();

        return actor.TryGetNetworkComponent(out var component) ? component : null;
    }

    /// <summary>
    /// A damage source asset by name
    /// </summary>
    internal static DamageSourceDefinition? DamageSource(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        if (damageSources == null)
        {
            damageSources = new Dictionary<string, DamageSourceDefinition>(StringComparer.Ordinal);

            foreach (var found in Resources.FindObjectsOfTypeAll<DamageSourceDefinition>())
                if (found != null && !damageSources.ContainsKey(found.name))
                    damageSources[found.name] = found;
        }

        return damageSources.TryGetValue(name, out var source) ? source : null;
    }
}

[PacketHandler((byte)PacketType.SlimeExplosion)]
internal sealed class SlimeExplosionHandler : BasePacketHandler<SlimeExplosionPacket>
{
    protected override bool Handle(SlimeExplosionPacket packet, IPEndPoint? _)
    {
        var actor = SlimeEventTargets.Find(packet.ActorId);

        if (actor == null) return true;

        if (actor.LocallyOwned)
            SettleBoom(actor.gameObject);

        var source = actor.gameObject;
        var damageSource = SlimeEventTargets.DamageSource(packet.DamageSource);

        ShowExplosion(source);

        if (!actor.LocallyOwned)
            StartCooldown(source);

        HandlingPacket = true;

        try
        {
            PhysicsUtil.Explode(source, packet.Radius, packet.Power, packet.MinPlayerDamage, packet.MaxPlayerDamage, damageSource!,
                packet.Ignites, packet.WakeSleepingSlimes);
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Failed to run the explosion of slime '{packet.ActorId.Value}': {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }

    private static void ShowExplosion(GameObject slime)
    {
        var boom = slime.GetComponent<BoomSlimeExplode>();
        var stomp = slime.GetComponent<FeralSlimeButtstomp>();
        var effect = boom && boom._explodeFX ? boom._explodeFX : stomp ? stomp.StompFX : null;

        if (effect) FXHelpers.SpawnAndPlayFX(effect, slime.transform.position, slime.transform.rotation);
    }

    private static void StartCooldown(GameObject slime)
    {
        var boom = slime.GetComponent<BoomSlimeExplode>();

        if (!boom) return;

        var now = UnityEngine.Time.timeAsDouble;
        var delay = (BoomSlimeExplode.BoomMinDelay + BoomSlimeExplode.BoomMaxDelay) / 2f;

        boom._nextExplodeDelayTime = delay;
        boom._nextPossibleExplode = now + delay;
        boom._nextRecoverTime = now + BoomSlimeExplode.ExplosionRecoveryTime;
        boom._state = (BoomSlimeExplode.State)2;
    }

    private static void SettleBoom(GameObject slime)
    {
        var boom = slime.GetComponent<BoomSlimeExplode>();

        if (!boom) return;

        boom._state = 0;
        boom._nextPossibleExplode = UnityEngine.Time.timeAsDouble + BoomSlimeExplode.BoomMinDelay;
    }
}

[PacketHandler((byte)PacketType.SlimeSpawnEffect)]
internal sealed class SlimeSpawnEffectHandler : BasePacketHandler<SlimeSpawnEffectPacket>
{
    protected override bool Handle(SlimeSpawnEffectPacket packet, IPEndPoint? _)
    {
        var actor = SlimeEventTargets.Find(packet.ActorId);

        if (actor == null || actor.LocallyOwned) return true;

        HandlingPacket = true;

        try
        {
            switch (packet.What)
            {
                case SlimeSpawnEffectPacket.Kind.TangleBud:
                    var tangle = actor.GetComponent<TangleSpawnBud>();

                    if (tangle != null)
                    {
                        var hit = new RaycastHit { point = packet.Position, normal = packet.Normal };

                        tangle.SpawnBudWithStalk(hit);
                    }

                    break;

                case SlimeSpawnEffectPacket.Kind.CrystalSpikesLarge:
                case SlimeSpawnEffectPacket.Kind.CrystalSpikesSmall:
                    var crystal = actor.GetComponent<CrystalSlimeLaunch>();

                    if (crystal != null)
                    {
                        var prefab = packet.What == SlimeSpawnEffectPacket.Kind.CrystalSpikesLarge ? crystal._launchSpawnLarge : crystal._launchSpawnSmall;

                        if (prefab) crystal.CreateSpikes(prefab, packet.Position);
                    }

                    break;
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Failed to show what slime '{packet.ActorId.Value}' spawned in the world: {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}