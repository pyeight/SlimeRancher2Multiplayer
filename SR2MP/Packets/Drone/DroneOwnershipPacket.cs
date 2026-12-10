using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Drone;

internal sealed class DroneOwnershipPacket : IPacket
{
    public long StationId;

    public string OwnerId = string.Empty;

    public string SenderId = string.Empty;

    /// <summary>
    /// How many times the drone has changed hands
    /// </summary>
    public int Number;

    public PacketType Type => PacketType.DroneOwnership;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(StationId);
        writer.WriteString(OwnerId);
        writer.WriteString(SenderId);
        writer.WritePackedInt(Number);
    }

    public void Deserialise(PacketReader reader)
    {
        StationId = reader.ReadPackedLong();
        OwnerId = reader.ReadPooledString()!;
        SenderId = reader.ReadPooledString()!;
        Number = reader.ReadPackedInt();
    }
}
