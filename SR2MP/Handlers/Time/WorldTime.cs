using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Utils;
using SR2MP.Packets.World;

namespace SR2MP.Handlers.Time;

[PacketHandler((byte)PacketType.WorldTime, HandlerType.Client)]
internal sealed class WorldTimeHandler : BasePacketHandler<WorldTimePacket>
{
    private static int seenEpoch = -1;

    static WorldTimeHandler() => Main.Client.OnConnected += _ => seenEpoch = -1;

    protected override bool Handle(WorldTimePacket packet, IPEndPoint? _)
    {
        if (IsInRanchHouse)
            return false;

        var worldModel = SceneContext.Instance.TimeDirector._worldModel;

        if (packet.Epoch < seenEpoch) return false;

        if (packet.Epoch > seenEpoch || packet.Time > worldModel.worldTime)
            worldModel.worldTime = packet.Time;

        seenEpoch = packet.Epoch;

        return false;
    }
}

[PacketHandler((byte)PacketType.WorldTime, HandlerType.Server)]
internal sealed class WorldTimeRequestHandler : BasePacketHandler<WorldTimePacket>
{
    protected override bool Handle(WorldTimePacket packet, IPEndPoint? _)
    {
        if (CheatsEnabled && packet.Time >= 0 && double.IsFinite(packet.Time))
            SceneContext.Instance.TimeDirector._worldModel.worldTime = packet.Time;

        return false;
    }
}