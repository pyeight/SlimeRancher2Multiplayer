using SR2MP.Api;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Internal;

/// <summary>
/// A mod message packet, used to send data to other players
/// </summary>
internal sealed class ModMessagePacket : IPacket
{
    public string Kind = string.Empty;

    [ClaimsSender]
    public string SenderId = string.Empty;

    /// <summary>
    /// Only for the host, not sent to others
    /// </summary>
    public bool HostOnly;

    public byte[] Data = Array.Empty<byte>();

    public PacketType Type => PacketType.ModMessage;
    public PacketReliability Reliability => PacketReliability.ReliableOrdered;
    public NetworkChannel Channel => NetworkChannel.API;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteString(Kind);
        writer.WriteString(SenderId);
        writer.WriteBool(HostOnly);
        writer.WritePackedUInt((uint)Data.Length);
        writer.WriteSpan(Data);
    }

    public void Deserialise(PacketReader reader)
    {
        Kind = reader.ReadString() ?? string.Empty;
        SenderId = reader.ReadString() ?? string.Empty;
        HostOnly = reader.ReadBool();

        var length = (int)reader.ReadPackedUInt();

        if (length is < 0 or > ModMessage.Largest)
        {
            Data = Array.Empty<byte>();
            return;
        }

        Data = new byte[length];
        reader.ReadToSpan(Data);
    }
}