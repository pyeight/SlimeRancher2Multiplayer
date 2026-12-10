using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal sealed class InitialMapPacket : IPacket
{
    public List<string?> UnlockedNodes = new();
    public List<string?> DiscoveredZones = new();

    public PacketType Type => PacketType.InitialMapEntries;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteList(UnlockedNodes, PacketWriterDels.String);
        writer.WriteList(DiscoveredZones, PacketWriterDels.String);
    }

    public void Deserialise(PacketReader reader)
    {
        UnlockedNodes = reader.ReadList(PacketReaderDels.String)!;
        DiscoveredZones = reader.ReadList(PacketReaderDels.String)!;
    }
}