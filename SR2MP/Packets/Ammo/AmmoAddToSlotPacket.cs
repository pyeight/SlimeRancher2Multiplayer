using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Ammo;

internal sealed class AmmoAddToSlotPacket() : FieldPacket(PacketType.AmmoAddToSlot, NetworkChannel.Ammo)
{
    public int Identifiable;
    public int SlotIndex;
    public int Count;
    public bool WasRadiant;
    public string? ID;

    protected override void Fields(FieldWire io)
    {
        io.PackedInt(ref Identifiable);
        io.PackedInt(ref SlotIndex);
        io.PackedInt(ref Count);
        io.PackedFlag(ref WasRadiant);
        io.MaybeText(ref ID);
    }
}