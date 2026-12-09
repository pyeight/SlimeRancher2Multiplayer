using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Components.Actor;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.SlimeProps)]
internal sealed class SlimePropsHandler : BasePacketHandler<SlimePropsPacket>
{
    protected override bool Handle(SlimePropsPacket packet, IPEndPoint? _)
    {
        if (ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)
            && model.Cast<ActorModel>().TryGetNetworkComponent(out var actor))
            actor.ShowProps(packet);

        return true;
    }
}

[PacketHandler((byte)PacketType.SlimeBurst)]
internal sealed class SlimeBurstHandler : BasePacketHandler<SlimeBurstPacket>
{
    protected override bool Handle(SlimeBurstPacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)
            || !model.Cast<ActorModel>().TryGetNetworkComponent(out var actor)
            || actor.LocallyOwned)
            return true;

        HandlingPacket = true;

        try
        {
            if (packet.What == SlimeBurstPacket.Kind.Daze)
                Daze(actor);
            else
                Roar(actor);
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Could not show the {packet.What} of slime '{packet.ActorId.Value}': {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }

    private static void Daze(NetworkActor actor)
    {
        var daze = actor.GetComponent<DazePeriodically>();

        if (!daze || !daze._config) return;

        var config = daze._config;
        var radius = daze._isLargo ? config.EffectRadiusLargo : config.EffectRadius;
        var at = actor.transform.position;

        DazeUtil.FireBurstEffect(daze._burstFX, at, actor.transform.rotation, radius);
        DazeUtil.DazeSurroundings(actor.gameObject, radius, config.DazeGroups, config.DazeAgitationAmount, config.KnockAngularDrag,
            config.KnockMagnitude, config.KnockSpinMagnitude, config.KnockDuration, config.KnockVerticalFactor, at,
            false, config.ResetDazeCooldownOfVictims);
    }

    private static void Roar(NetworkActor actor)
    {
        var roar = actor.GetComponent<SaberSlimeRoar>();

        if (!roar) return;

        if (roar._fx) FXHelpers.SpawnAndPlayFX(roar._fx, actor.transform.position, actor.transform.rotation);

        roar.Explode();
    }
}