using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.SlimeBehaviour)]
internal sealed class SlimeBehaviourHandler : BasePacketHandler<SlimeBehaviourPacket>
{
    protected override bool Handle(SlimeBehaviourPacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)) return true;

        var actor = model.Cast<ActorModel>();

        if (!actor.TryGetNetworkComponent(out var networkComponent)) return true;

        networkComponent.ApplyMirroredBehaviour(packet.Behaviour, packet.State);

        return true;
    }
}

[PacketHandler((byte)PacketType.SlimeTimers)]
internal sealed class SlimeTimersHandler : BasePacketHandler<SlimeTimersPacket>
{
    protected override bool Handle(SlimeTimersPacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)) return true;

        var actor = model.Cast<ActorModel>();

        if (!actor.TryGetNetworkComponent(out var networkComponent)) return true;

        if (!networkComponent.LocallyOwned)
            networkComponent.StoreTimers(packet.Timers);

        return true;
    }
}