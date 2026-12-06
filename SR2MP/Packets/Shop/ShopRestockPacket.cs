using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Shop;

internal sealed class ShopRestockPacket : IPacket
{
    public string CategoryId;
    public int Seed;

    public PacketType Type => PacketType.ShopRestock;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(CategoryId);
        writer.WriteInt(Seed);
    }

    public void Deserialise(PacketReader reader)
    {
        CategoryId = reader.ReadPooledString()!;
        Seed       = reader.ReadInt();
    }
}