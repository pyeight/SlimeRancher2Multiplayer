using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Ammo;

internal sealed class AmmoAddPacket() : FieldPacket(PacketType.AmmoAdd, NetworkChannel.Ammo)
{
    public int Identifiable;
    public int Count;
    public bool WasRadiant;
    public string? ID;

    protected override void Fields(FieldWire io)
    {
        io.PackedInt(ref Identifiable);
        io.PackedInt(ref Count);
        io.PackedFlag(ref WasRadiant);
        io.MaybeText(ref ID);
    }
}