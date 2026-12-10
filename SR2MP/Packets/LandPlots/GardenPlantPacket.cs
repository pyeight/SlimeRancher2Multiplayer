using SR2MP.Packets.Utils;

namespace SR2MP.Packets.LandPlots;

internal sealed class GardenPlantPacket() : FieldPacket(PacketType.GardenPlant, NetworkChannel.Landplots)
{
    public string ID = string.Empty;
    public int ActorType;

    protected override void Fields(FieldWire io)
    {
        io.PackedInt(ref ActorType);
        io.Text(ref ID);
    }
}