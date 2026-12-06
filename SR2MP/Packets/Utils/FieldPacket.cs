namespace SR2MP.Packets.Utils;

/// <summary>
/// A packet that is nothing but a list of fields
/// </summary>
internal abstract class FieldPacket(PacketType type, NetworkChannel channel, PacketReliability reliability = PacketReliability.Reliable) : IPacket
{
    public PacketType Type => type;

    public PacketReliability Reliability => reliability;

    public NetworkChannel Channel => channel;

    protected abstract void Fields(FieldWire io);

    public void Serialise(PacketWriter writer) => Fields(new FieldWire(writer));

    public void Deserialise(PacketReader reader) => Fields(new FieldWire(reader));
}

/// <summary>
/// A record inside a packet that is nothing but a list of fields
/// </summary>
internal abstract class FieldRecord : INetObject
{
    protected abstract void Fields(FieldWire io);

    public void Serialise(PacketWriter writer) => Fields(new FieldWire(writer));

    public void Deserialise(PacketReader reader) => Fields(new FieldWire(reader));
}