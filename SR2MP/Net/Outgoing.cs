using SR2MP.Api;
using SR2MP.Packets.Api;
using SR2MP.Packets.Utils;
using LPacket = Lattice.Packets.IPacket;
using LReader = Lattice.Packets.PacketReader;
using LReliability = Lattice.Packets.PacketReliability;
using LWriter = Lattice.Packets.PacketWriter;

namespace SR2MP.Net;

/// <summary>
/// One of this mod's packets on its way out through Lattice
/// </summary>
internal readonly struct Outgoing<T> : LPacket where T : IPacket
{
    private readonly T packet;

    internal Outgoing(T packet) => this.packet = packet;

    public ushort Type => (byte)packet.Type;

    public LReliability Reliability => (LReliability)(byte)packet.Reliability;

    public Lattice.Packets.NetworkChannel Channel => (byte)packet.Channel;

    public void Serialise(LWriter writer)
    {
        using (var view = PacketWriter.Over(writer))
            packet.Serialise(view);
    }

    public void Deserialise(LReader reader) => throw new NotSupportedException("Received packets are read by their handlers");
}

/// <summary>
/// Another mod's packet on its way out
/// </summary>
internal readonly struct OutgoingCustom<T> : LPacket where T : ICustomPacket
{
    private readonly ApiPacket header;
    private readonly T data;

    private OutgoingCustom(ApiPacket header, T data)
    {
        this.header = header;
        this.data = data;
    }

    internal static bool TryCreate(T data, out OutgoingCustom<T> packet)
    {
        if (!ApiHandlers.CurrentNetIdMapping2.TryGetValue(data.GetType(), out var modId))
        {
            SrLogger.LogWarning($"Cannot send API packet: No ModId registered for custom packet type {data.GetType().FullName}.");

            packet = default;
            return false;
        }

        packet = new OutgoingCustom<T>(new ApiPacket(data.Reliability, data.Channel, modId), data);
        return true;
    }

    public ushort Type => (byte)PacketType.ApiCall;

    public LReliability Reliability => (LReliability)(byte)header.Reliability;

    public Lattice.Packets.NetworkChannel Channel => (byte)header.Channel;

    public void Serialise(LWriter writer)
    {
        using (var view = PacketWriter.Over(writer))
        {
            header.Serialise(view);
            view.WriteCustomPacket(data);
        }
    }

    public void Deserialise(LReader reader) => throw new NotSupportedException("Received packets are read by their handlers");
}