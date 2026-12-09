using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal sealed class InitialHydroShowersPacket() : FieldPacket(PacketType.InitialHydroShowers, NetworkChannel.WorldState)
{
    internal sealed class Shower : INetObject
    {
        public string ID = string.Empty;
        public int DepositedAmount;
        public double WaterUntil;
        public double NextShower;

        public void Serialise(PacketWriter writer)
        {
            writer.WriteString(ID);
            writer.WritePackedInt(DepositedAmount);
            writer.WriteDouble(WaterUntil);
            writer.WriteDouble(NextShower);
        }

        public void Deserialise(PacketReader reader)
        {
            ID = reader.ReadPooledString()!;
            DepositedAmount = reader.ReadPackedInt();
            WaterUntil = reader.ReadDouble();
            NextShower = reader.ReadDouble();
        }
    }

    public List<Shower> Showers = new();

    protected override void Fields(FieldWire io) => io.Records(ref Showers);
}