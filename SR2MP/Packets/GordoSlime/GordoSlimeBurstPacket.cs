using SR2MP.Packets.Utils;

namespace SR2MP.Packets.GordoSlime;

internal sealed class GordoSlimeBurstPacket() : FieldPacket(PacketType.GordoSlimeBurst, NetworkChannel.WorldState)
{
    public string ID = string.Empty;

    protected override void Fields(FieldWire io) => io.Text(ref ID);
}