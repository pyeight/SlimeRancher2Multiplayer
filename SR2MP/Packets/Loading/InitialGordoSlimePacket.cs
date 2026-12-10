using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal sealed class InitialGordoSlimesPacket() : FieldPacket(PacketType.InitialGordoSlimes, NetworkChannel.WorldState)
{
    internal sealed class GordoSlime : FieldRecord
    {
        public string Id = string.Empty;
        public int GordoSlimeType;
        public int EatenCount;
        public int RequiredEatCount;
        public bool WasSeen;
        public bool Popped;

        protected override void Fields(FieldWire io)
        {
            io.Text(ref Id);
            io.PackedInt(ref GordoSlimeType);
            io.PackedInt(ref EatenCount);
            io.PackedInt(ref RequiredEatCount);
            io.PackedFlag(ref WasSeen);
            io.PackedFlag(ref Popped);
        }
    }

    public List<GordoSlime> GordoSlimes = new();

    protected override void Fields(FieldWire io) => io.Records(ref GordoSlimes);
}