using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal sealed class InitialPalettesPacket : IPacket
{
    public List<string?> Owned;

    public PacketType Type => PacketType.InitialPalettes;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer) => writer.WriteList(Owned, PacketWriterDels.String);

    public void Deserialise(PacketReader reader) => Owned = reader.ReadList(PacketReaderDels.String)!;
}