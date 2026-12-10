using SR2MP.Packets.Utils;

namespace SR2MP.Packets.LandPlots;

internal sealed class GardenOwnershipPacket : IPacket
{
    internal struct Entry : INetObject
    {
        public string GardenId;

        /// <summary>
        /// Empty when the owner lets the garden go
        /// </summary>
        public string OwnerId;

        /// <summary>
        /// How many times the garden has changed hands
        /// </summary>
        public int Number;

        public readonly void Serialise(PacketWriter writer)
        {
            writer.WriteString(GardenId);
            writer.WriteString(OwnerId);
            writer.WritePackedInt(Number);
        }

        public void Deserialise(PacketReader reader)
        {
            GardenId = reader.ReadPooledString()!;
            OwnerId = reader.ReadPooledString() ?? string.Empty;
            Number = reader.ReadPackedInt();
        }
    }

    public List<Entry> Entries;

    public PacketType Type => PacketType.GardenOwnership;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Landplots;

    public void Serialise(PacketWriter writer)
        => writer.WriteList(Entries, PacketWriterDels.NetObject<Entry>.Writer);

    public void Deserialise(PacketReader reader)
        => Entries = reader.ReadList(PacketReaderDels.NetObject<Entry>.Reader)!;
}