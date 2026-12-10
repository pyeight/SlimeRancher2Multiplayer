using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Geyser;

internal sealed class GeyserTriggerPacket() : FieldPacket(PacketType.GeyserTrigger, NetworkChannel.WorldState)
{
    public string ObjectPath = string.Empty;
    public float Duration;

    protected override void Fields(FieldWire io)
    {
        io.Single(ref Duration);
        io.Text(ref ObjectPath);
    }
}