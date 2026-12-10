using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.ActorSpawn)]
internal sealed class ActorSpawnHandler : BasePacketHandler<ActorSpawnPacket>
{
    protected override bool Handle(ActorSpawnPacket packet, IPEndPoint? _)
    {
        if (ActorManager.Actors.ContainsKey(packet.ActorId.Value))
        {
            SrLogger.LogDebug($"Actor {packet.ActorId.Value} already exists");
            return false;
        }

        ActorManager.TrySpawnNetworkActor(
            packet.ActorId, packet.Position, packet.Rotation, packet.ActorType, packet.SceneGroup, out var actor,
            packet.PrimaryAppearance, packet.SecondaryAppearance, packet.Emotions, packet.Sleeping,
            packet.SpawnType == (byte)ActorSpawnType.Gadget ? packet.ChargeupTime : 0);

        if (actor == null)
            return true;
        
        // Gadgets have no NetworkActor component
        if (actor.TryGetNetworkComponent(out var networkComponent))
        {
            NetworkActorManager.Owners.Record(packet.ActorId.Value, packet.OwnerId, 0);
            networkComponent.LocallyOwned = false;
            networkComponent.CachedLocallyOwned = false;
        }

        switch (packet.SpawnType)
        {
            case (byte)ActorSpawnType.Sprinkle when packet.MaterialIndex != (byte)SprinkleMaterialType.none:
            {
                var gameObj = actor.GetGameObject();
                if (gameObj)
                    StartCoroutine(NetworkActorManager.ApplySprinkleMaterial(gameObj, (SprinkleMaterialType)packet.MaterialIndex));
                break;
            }

            case (byte)ActorSpawnType.Slime when packet.Radiancy != (byte)ActorAppearanceType.Default:
            {
                var slime = actor.TryCast<SlimeModel>();
                if (slime != null)
                    NetworkActorManager.ApplyRadiancy(slime, (ActorAppearanceType)packet.Radiancy);
                break;
            }
        }

        return true;
    }
}