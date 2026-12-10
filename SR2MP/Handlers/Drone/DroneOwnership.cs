using System.Net;
using SR2MP.Components.Drone;
using SR2MP.Handlers.Internal;
using SR2MP.Shared.Managers;
using SR2MP.Packets.Drone;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Drone;

[PacketHandler((byte)PacketType.DroneOwnership)]
internal sealed class DroneOwnershipHandler : BasePacketHandler<DroneOwnershipPacket>
{
    protected override bool Handle(DroneOwnershipPacket packet, IPEndPoint? _)
    {
        var owners = NetworkDroneManager.Owners;

        if (!owners.Record(packet.StationId, packet.OwnerId, packet.Number))
        {
            var ours = owners[packet.StationId];

            if (packet.OwnerId != LocalID && ours.Owner == LocalID)
                NetworkDroneManager.SendOwnership(packet.StationId, ours);

            return true;
        }

        if (!NetworkDrone.Drones.TryGetValue(packet.StationId, out var drone) || !drone) return true;

        drone.LocallyOwned = packet.OwnerId == LocalID;

        if (packet.OwnerId.Length == 0 && !drone.IsHibernated
                                       && NetworkActorManager.IsNearestPlayer(drone.transform.position, packet.SenderId))
            drone.ClaimOwnership();

        return true;
    }
}