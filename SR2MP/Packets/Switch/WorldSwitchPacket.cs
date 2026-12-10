using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Switch;

internal sealed class WorldSwitchPacket() : FieldPacket(PacketType.SwitchActivate, NetworkChannel.WorldState)
{
    public string ID = string.Empty;
    public SwitchHandler.State State;
    public bool Immediate;

    protected override void Fields(FieldWire io)
    {
        io.Flag(ref Immediate);
        io.PackedKind(ref State);
        io.Text(ref ID);
    }
}