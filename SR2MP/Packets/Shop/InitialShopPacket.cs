using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Shop;

internal sealed class InitialShopPacket : IPacket
{
    internal sealed class Category
    {
        public string Id;
        public int Seed;
        public List<(string Item, byte Unlock, int Count)> Purchases = new();
    }

    public int SeedBase;

    public List<Category> Categories = new();

    public PacketType Type => PacketType.InitialShop;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteInt(SeedBase);
        writer.WritePackedInt(Categories.Count);

        foreach (var category in Categories)
        {
            writer.WriteString(category.Id);
            writer.WriteInt(category.Seed);
            writer.WritePackedInt(category.Purchases.Count);

            foreach (var (item, unlock, count) in category.Purchases)
            {
                writer.WriteString(item);
                writer.WriteByte(unlock);
                writer.WritePackedInt(count);
            }
        }
    }

    public void Deserialise(PacketReader reader)
    {
        SeedBase = reader.ReadInt();
        Categories = new List<Category>();

        var categories = reader.ReadPackedInt();

        for (var i = 0; i < categories; i++)
        {
            var category = new Category
            {
                Id   = reader.ReadPooledString()!,
                Seed = reader.ReadInt()
            };

            var purchases = reader.ReadPackedInt();

            for (var p = 0; p < purchases; p++)
                category.Purchases.Add((reader.ReadPooledString()!, reader.ReadByte(), reader.ReadPackedInt()));

            Categories.Add(category);
        }
    }
}