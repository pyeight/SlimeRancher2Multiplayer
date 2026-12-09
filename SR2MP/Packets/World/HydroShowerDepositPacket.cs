using SR2MP.Packets.Utils;

namespace SR2MP.Packets.World;

internal sealed class HydroShowerDepositPacket() : FieldPacket(PacketType.HydroShowerDeposit, NetworkChannel.WorldState)
{
    public string ID = string.Empty;
    public int Identifiable;
    public bool Filled;
    public int DepositedAmount;
    public double WaterUntil;
    public double NextShower;

    protected override void Fields(FieldWire io)
    {
        io.Text(ref ID);
        io.PackedInt(ref Identifiable);
        io.Flag(ref Filled);
        io.PackedInt(ref DepositedAmount);
        io.Double(ref WaterUntil);
        io.Double(ref NextShower);
    }
}