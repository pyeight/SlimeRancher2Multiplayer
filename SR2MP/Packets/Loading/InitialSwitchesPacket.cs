using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal sealed class InitialSwitchesPacket() : FieldPacket(PacketType.InitialSwitches, NetworkChannel.WorldState)
{
    internal sealed class Switch : FieldRecord
    {
        public string ID = string.Empty;
        public SwitchHandler.State State;

        protected override void Fields(FieldWire io)
        {
            io.PackedKind(ref State);
            io.Text(ref ID);
        }
    }

    public List<Switch> Switches = new();

    protected override void Fields(FieldWire io) => io.Records(ref Switches);
}