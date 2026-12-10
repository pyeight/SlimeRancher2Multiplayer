using SR2MP.Packets.Utils;

namespace SR2MP.Packets.GordoSlime;

internal sealed class GordoSlimeFeedPacket() : FieldPacket(PacketType.GordoSlimeFeed, NetworkChannel.WorldState)
{
    public string ID = string.Empty;
    public int NewFoodCount;
    public int RequiredFoodCount;
    public int GordoSlimeType;
    public bool Favourite;

    protected override void Fields(FieldWire io)
    {
        io.Flag(ref Favourite);
        io.PackedInt(ref GordoSlimeType);
        io.PackedInt(ref RequiredFoodCount);
        io.PackedInt(ref NewFoodCount);
        io.Text(ref ID);
    }
}