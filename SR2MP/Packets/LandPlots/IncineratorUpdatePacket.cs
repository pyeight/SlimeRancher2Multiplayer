using SR2MP.Packets.Utils;

namespace SR2MP.Packets.LandPlots;

internal sealed class IncineratorUpdatePacket : IPacket
{
    public string IncineratorId;
    public float Amount;
    
    public PacketType Type => PacketType.IncineratorUpdate;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Landplots;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(IncineratorId);
        writer.WriteFloat(Amount);
    }

    public void Deserialise(PacketReader reader)
    {
        IncineratorId = reader.ReadPooledString()!;
        Amount = reader.ReadFloat();
    }
}