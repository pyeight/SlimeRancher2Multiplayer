using System.Net;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Sanctuary;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Sanctuary;

[PacketHandler((byte)PacketType.DecoSpawnerState)]
internal sealed class DecoSpawnerStateHandler : BasePacketHandler<DecoSpawnerStatePacket>
{
    protected override bool Handle(DecoSpawnerStatePacket packet, IPEndPoint? _)
    {
        HandlingPacket = true;

        try
        {
            NetworkSanctuaryManager.ApplyDeco(packet);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}

[PacketHandler((byte)PacketType.RadiantLost)]
internal sealed class RadiantLostHandler : BasePacketHandler<RadiantLostPacket>
{
    protected override bool Handle(RadiantLostPacket packet, IPEndPoint? _)
    {
        if (!Main.SyncRadiants) return true;

        var director = NetworkSanctuaryManager.RadiantDirector;

        if (director == null || !ActorManager.ActorTypes.TryGetValue(packet.TypeId, out var type) || type == null) return true;

        HandlingPacket = true;

        try
        {
            director.MarkRadiantAsLost(type, packet.LostTime, packet.IsLargo, packet.Count);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}

[PacketHandler((byte)PacketType.RadiantReturned)]
internal sealed class RadiantReturnedHandler : BasePacketHandler<RadiantReturnedPacket>
{
    protected override bool Handle(RadiantReturnedPacket packet, IPEndPoint? _)
    {
        if (!Main.SyncRadiants) return true;

        var model = GameState?.GetRadiantSlimesModel();

        if (model == null) return true;

        if (model.LostRadiantIdQueue != null && model.LostRadiantIdQueue.Count > 0) model.LostRadiantIdQueue.Dequeue();
        if (model.LostRadiantTimeQueue != null && model.LostRadiantTimeQueue.Count > 0) model.LostRadiantTimeQueue.Dequeue();

        model.LastTimeLostRadiantRespawned = packet.ReturnedTime;

        return true;
    }
}

[PacketHandler((byte)PacketType.RadiantBag)]
internal sealed class RadiantBagHandler : BasePacketHandler<RadiantBagPacket>
{
    protected override bool Handle(RadiantBagPacket packet, IPEndPoint? _)
    {
        if (!Main.SyncRadiants) return true;

        var bags = GameState?.GetRadiantSlimesModel()?.RadiantShuffleBags;

        if (bags == null || !ActorManager.ActorTypes.TryGetValue(packet.TypeId, out var type) || type == null) return true;

        bags[type] = new RadiantShuffleBag(packet.CurrentIndex, packet.RadiantIndex, packet.Size);

        return true;
    }
}

[PacketHandler((byte)PacketType.RadiantCollected)]
internal sealed class RadiantCollectedHandler : BasePacketHandler<RadiantCollectedPacket>
{
    protected override bool Handle(RadiantCollectedPacket packet, IPEndPoint? _)
    {
        if (!Main.SyncRadiants) return true;

        var model = GameState?.GetRadiantSlimesModel();

        if (model == null || !ActorManager.ActorTypes.TryGetValue(packet.TypeId, out var type) || type == null) return true;

        model.RadiantsCollected.TryGetValue(type, out var count);

        model.RadiantsCollected[type]  = count + 1;
        model.LastTimeRadiantCollected = packet.Time;

        return true;
    }
}

[PacketHandler((byte)PacketType.InitialRadiant, HandlerType.Client)]
internal sealed class InitialRadiantHandler : BasePacketHandler<InitialRadiantPacket>
{
    protected override bool Handle(InitialRadiantPacket packet, IPEndPoint? _)
    {
        if (!Main.SyncRadiants) return false;

        var model = GameState?.GetRadiantSlimesModel();

        if (model == null || model.LostRadiantIdQueue == null || model.LostRadiantTimeQueue == null) return false;

        model.LostRadiantIdQueue.Clear();
        model.LostRadiantTimeQueue.Clear();

        for (var i = 0; i < packet.Types.Count; i++)
        {
            if (!ActorManager.ActorTypes.TryGetValue(packet.Types[i], out var type) || type == null) continue;

            model.LostRadiantIdQueue.Enqueue(type);
            model.LostRadiantTimeQueue.Enqueue(packet.Times[i]);
        }

        model.LastTimeLostRadiantRespawned = packet.LastReturned;
        model.LastTimeRadiantCollected     = packet.LastCollected;

        foreach (var bag in packet.Bags)
            if (ActorManager.ActorTypes.TryGetValue(bag[0], out var bagType) && bagType != null)
                model.RadiantShuffleBags[bagType] = new RadiantShuffleBag(bag[1], bag[2], bag[3]);

        foreach (var (typeId, count) in packet.Collected)
            if (ActorManager.ActorTypes.TryGetValue(typeId, out var collectedType) && collectedType != null)
                model.RadiantsCollected[collectedType] = count;

        return false;
    }
}