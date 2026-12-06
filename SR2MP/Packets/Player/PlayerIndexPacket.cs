using SR2MP.Net;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Player;

internal sealed class PlayerIndexPacket : IPacket
{
    private const int MaxEntries = 64;

    public PlayerEntry[] Entries = Array.Empty<PlayerEntry>();

    public PacketType Type => PacketType.PlayerIndex;
    public PacketReliability Reliability => PacketReliability.ReliableOrdered;
    public NetworkChannel Channel => NetworkChannel.Important;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedUInt((uint)Entries.Length);

        foreach (var entry in Entries)
        {
            writer.WritePackedUInt(entry.Slot);
            writer.WritePackedUInt((uint)entry.Generation);
            writer.WriteString(entry.PlayerId);
            writer.WriteString(entry.Username);
            writer.WriteBool(entry.Verified);
        }
    }

    public void Deserialise(PacketReader reader)
    {
        var count = (int)reader.ReadPackedUInt();

        if (count is < 0 or > MaxEntries)
            throw new InvalidDataException($"A player index of {count} entries is not one this mod sends");

        Entries = new PlayerEntry[count];

        for (var i = 0; i < count; i++)
        {
            Entries[i] = new PlayerEntry
            {
                Slot = (ushort)reader.ReadPackedUInt(),
                Generation = (int)reader.ReadPackedUInt(),
                PlayerId = reader.ReadString() ?? string.Empty,
                Username = reader.ReadString() ?? string.Empty,
                Verified = reader.ReadBool()
            };
        }
    }
}