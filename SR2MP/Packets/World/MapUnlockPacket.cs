using SR2MP.Packets.Utils;

namespace SR2MP.Packets.World;

internal sealed class MapUnlockPacket() : FieldPacket(PacketType.MapUnlock, NetworkChannel.WorldState)
{
    public string NodeID = string.Empty;

    public bool IsZone;

    protected override void Fields(FieldWire io)
    {
        io.Text(ref NodeID);
        io.Flag(ref IsZone);
    }
}