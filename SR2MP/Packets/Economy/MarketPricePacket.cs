using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Economy;

internal sealed class MarketPricePacket : IPacket
{
    public (float Current, float Previous)[] Prices = Array.Empty<(float, float)>();

    public PacketType Type => PacketType.MarketPriceChange;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Economy;

    public void Serialise(PacketWriter writer)
        => writer.WriteArray(Prices, PacketWriterDels.Tuple<(float, float)>.Writer);

    public void Deserialise(PacketReader reader)
        => Prices = reader.ReadArray(PacketReaderDels.Tuple<(float, float)>.Reader)!;
}