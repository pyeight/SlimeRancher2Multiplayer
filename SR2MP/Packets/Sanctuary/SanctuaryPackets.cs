using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Sanctuary;

internal sealed class SanctuaryThemeUnlockPacket : IPacket
{
    public string ThemeId;

    public PacketType Type => PacketType.SanctuaryThemeUnlock;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer) => writer.WriteString(ThemeId);

    public void Deserialise(PacketReader reader) => ThemeId = reader.ReadPooledString()!;
}

internal sealed class SanctuaryRoomThemePacket : IPacket
{
    public string RoomId;
    public string ThemeId;

    public PacketType Type => PacketType.SanctuaryRoomTheme;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(RoomId);
        writer.WriteString(ThemeId);
    }

    public void Deserialise(PacketReader reader)
    {
        RoomId  = reader.ReadPooledString()!;
        ThemeId = reader.ReadPooledString()!;
    }
}

internal sealed class InitialSanctuaryPacket : IPacket
{
    public List<string?> OwnedThemes = new();
    public List<(string Room, string Theme)> Rooms = new();

    public PacketType Type => PacketType.InitialSanctuary;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteList(OwnedThemes, PacketWriterDels.String);
        writer.WritePackedInt(Rooms.Count);

        foreach (var (room, theme) in Rooms)
        {
            writer.WriteString(room);
            writer.WriteString(theme);
        }
    }

    public void Deserialise(PacketReader reader)
    {
        OwnedThemes = reader.ReadList(PacketReaderDels.String)!;
        Rooms       = new List<(string, string)>();

        var count = reader.ReadPackedInt();

        for (var i = 0; i < count; i++)
            Rooms.Add((reader.ReadPooledString()!, reader.ReadPooledString()!));
    }
}