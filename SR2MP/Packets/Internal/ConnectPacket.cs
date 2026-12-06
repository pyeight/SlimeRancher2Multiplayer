using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Internal;

internal sealed class ConnectPacket : IPacket
{
    public string Username = string.Empty;

    public PacketType Type => PacketType.Connect;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Important;

    public void Serialise(PacketWriter writer) => writer.WriteString(Username);

    public void Deserialise(PacketReader reader) => Username = reader.ReadPooledString() ?? string.Empty;
}