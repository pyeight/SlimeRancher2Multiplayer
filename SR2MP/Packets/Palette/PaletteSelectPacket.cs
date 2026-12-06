using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Palette;

internal sealed class PaletteSelectPacket : IPacket
{
    [ClaimsSender]
    public string PlayerId;
    public string PaletteId;

    public PacketType Type => PacketType.PaletteSelect;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(PlayerId);
        writer.WriteString(PaletteId ?? string.Empty);
    }

    public void Deserialise(PacketReader reader)
    {
        PlayerId  = reader.ReadPooledString()!;
        PaletteId = reader.ReadPooledString() ?? string.Empty;
    }
}