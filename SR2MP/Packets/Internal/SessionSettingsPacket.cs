using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Internal;

internal sealed class SessionSettingsPacket : IPacket
{
    public bool AllowCheats;
    public bool VoiceProximity;
    public bool SeparateUpgrades;
    public string ChangedBy;

    public PacketType Type => PacketType.SessionSettings;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Important;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedBool(AllowCheats);
        writer.WritePackedBool(VoiceProximity);
        writer.WritePackedBool(SeparateUpgrades);
        writer.WriteString(ChangedBy);
    }

    public void Deserialise(PacketReader reader)
    {
        AllowCheats      = reader.ReadPackedBool();
        VoiceProximity   = reader.ReadPackedBool();
        SeparateUpgrades = reader.ReadPackedBool();
        ChangedBy        = reader.ReadPooledString()!;
    }
}