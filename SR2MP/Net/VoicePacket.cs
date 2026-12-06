using System.Text;
using Lattice.Packets;

namespace SR2MP.Net;

internal sealed class VoicePacket : IPacket
{
    private const int IdLength = 16;

    public string SenderId = string.Empty;
    public ushort Sequence;
    public byte[] Audio = Array.Empty<byte>();

    public ushort Type => LatticeLink.VoiceId;

    public PacketReliability Reliability => PacketReliability.Unreliable;

    public NetworkChannel Channel => (byte)Packets.Utils.NetworkChannel.Voice;

    public void Serialise(PacketWriter writer)
    {
        var id = new byte[IdLength];

        Encoding.ASCII.GetBytes(SenderId.AsSpan(0, Math.Min(IdLength, SenderId.Length)), id);

        writer.WriteSpan(id);
        writer.WriteUShort(Sequence);
        writer.WriteUShort((ushort)Audio.Length);
        writer.WriteSpan(Audio);
    }

    public void Deserialise(PacketReader reader)
    {
        var id = new byte[IdLength];

        reader.ReadToSpan(id);

        SenderId = Encoding.ASCII.GetString(id).TrimEnd('\0');
        Sequence = reader.ReadUShort();

        var length = reader.ReadUShort();

        if (length > Shared.Voice.VoiceFormat.MaxEncodedBytes)
        {
            Audio = Array.Empty<byte>();
            return;
        }

        Audio = new byte[length];

        reader.ReadToSpan(Audio);
    }
}