using SR2MP.Packets.Utils;

namespace SR2MP.Packets.GordoSlime;

internal sealed class GordoSlimeFeedPacket : IPacket
{
    public string ID;
    public int NewFoodCount;

    // Needed for unregistered gordos.
    public int RequiredFoodCount;
    public int GordoSlimeType;

    public bool Favourite;

    public PacketType Type => PacketType.GordoSlimeFeed;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(ID);
        writer.WritePackedInt(NewFoodCount);
        writer.WritePackedInt(RequiredFoodCount);
        writer.WritePackedInt(GordoSlimeType);
        writer.WriteBool(Favourite);
    }

    public void Deserialise(PacketReader reader)
    {
        ID = reader.ReadPooledString()!;
        NewFoodCount = reader.ReadPackedInt();
        RequiredFoodCount = reader.ReadPackedInt();
        GordoSlimeType = reader.ReadPackedInt();
        Favourite = reader.ReadBool();
    }
}