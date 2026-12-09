using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Player;

internal sealed class PlayerStatePacket : IPacket
{
    [Flags]
    internal enum Parts : byte
    {
        None = 0,
        Position = 1 << 0,
        Upgrades = 1 << 1,
        Restore = 1 << 2,

        /// <summary>
        /// Only apply the vacpack
        /// </summary>
        InventoryOnly = 1 << 3,

        /// <summary>
        /// How many of each upgrade component they hold
        /// </summary>
        Components = 1 << 4
    }

    [ClaimsSender]
    public string PlayerId = string.Empty;
    public Parts Included;

    public float Health;
    public float Energy;
    public int SelectedSlot;

    public int UnlockedSlots;

    public List<NetworkPlayerSlot> Inventory = new();

    public Vector3 Position;
    public Quaternion Rotation = Quaternion.identity;
    public int SceneGroup;

    public string VacPalette = string.Empty;

    public Dictionary<int, int> Upgrades = new();
    public Dictionary<string, int> Components = new();

    public bool Restore => (Included & Parts.Restore) != 0;
    public bool InventoryOnly => (Included & Parts.InventoryOnly) != 0;
    public bool HasPosition => (Included & Parts.Position) != 0;
    public bool HasUpgrades => (Included & Parts.Upgrades) != 0;
    public bool HasComponents => (Included & Parts.Components) != 0;

    public PacketType Type => PacketType.PlayerState;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Important;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(PlayerId);
        writer.WriteByte((byte)Included);

        writer.WriteFloat(Health);
        writer.WriteFloat(Energy);
        writer.WritePackedInt(SelectedSlot);
        writer.WritePackedInt(UnlockedSlots);
        writer.WriteList(Inventory, PacketWriterDels.NetObject<NetworkPlayerSlot>.Writer);

        writer.WriteString(VacPalette);

        if (HasPosition)
        {
            writer.WriteVector3(SR2MP.Api.Coordinates.Out(Position, player: true));
            writer.WritePackedQuaternion(Rotation);
            writer.WritePackedInt(SceneGroup);
        }

        if (HasUpgrades)
            writer.WriteDictionary(Upgrades, PacketWriterDels.PackedInt, PacketWriterDels.PackedInt);

        if (HasComponents)
            writer.WriteDictionary(Components, PacketWriterDels.String, PacketWriterDels.PackedInt);
    }

    public void Deserialise(PacketReader reader)
    {
        PlayerId = reader.ReadPooledString()!;
        Included = (Parts)reader.ReadByte();

        Health = reader.ReadFloat();
        Energy = reader.ReadFloat();
        SelectedSlot = reader.ReadPackedInt();
        UnlockedSlots = reader.ReadPackedInt();
        Inventory = reader.ReadList(PacketReaderDels.NetObject<NetworkPlayerSlot>.Reader)!;

        VacPalette = reader.ReadString() ?? string.Empty;

        if (HasPosition)
        {
            Position = SR2MP.Api.Coordinates.In(reader.ReadVector3(), player: true);
            Rotation = reader.ReadPackedQuaternion();
            SceneGroup = reader.ReadPackedInt();
        }

        if (HasUpgrades)
            Upgrades = reader.ReadDictionary(PacketReaderDels.PackedInt, PacketReaderDels.PackedInt)!;

        if (HasComponents)
            Components = reader.ReadDictionary(PacketReaderDels.String, PacketReaderDels.PackedInt)!;
    }
}

/// <summary>
/// One occupied vacpack slot
/// </summary>
internal struct NetworkPlayerSlot : INetObject
{
    public int SlotIndex;
    public int Identifiable;
    public int Count;
    public bool Radiant;

    public readonly void Serialise(PacketWriter writer)
    {
        writer.WritePackedInt(SlotIndex);
        writer.WritePackedInt(Identifiable);
        writer.WritePackedInt(Count);
        writer.WritePackedBool(Radiant);
    }

    public void Deserialise(PacketReader reader)
    {
        SlotIndex = reader.ReadPackedInt();
        Identifiable = reader.ReadPackedInt();
        Count = reader.ReadPackedInt();
        Radiant = reader.ReadPackedBool();
    }
}