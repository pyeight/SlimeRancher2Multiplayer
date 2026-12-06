using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Shop;

internal sealed class ShopPurchasePacket : IPacket
{
    public string CategoryId;
    public int Seed;
    public string ItemId;
    public byte UnlockType;
    public int Count;

    public PacketType Type => PacketType.ShopPurchase;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(CategoryId);
        writer.WriteInt(Seed);
        writer.WriteString(ItemId);
        writer.WriteByte(UnlockType);
        writer.WritePackedInt(Count);
    }

    public void Deserialise(PacketReader reader)
    {
        CategoryId = reader.ReadPooledString()!;
        Seed       = reader.ReadInt();
        ItemId     = reader.ReadPooledString()!;
        UnlockType = reader.ReadByte();
        Count      = reader.ReadPackedInt();
    }
}