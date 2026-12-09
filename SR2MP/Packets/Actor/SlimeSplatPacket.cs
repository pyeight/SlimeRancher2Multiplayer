using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimeSplatPacket : IPacket
{
    internal enum Kind : byte
    {
        Decal = 0,
        Particles = 1
    }

    public ActorId ActorId;
    public Kind What;
    public byte SplatType;
    public Vector3 Position;
    public float BaseScale;
    public Vector3 Velocity;
    public Vector3 Normal;
    public Color Color;
    public float Life;

    public PacketType Type => PacketType.SlimeSplat;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteByte((byte)What);
        writer.WriteByte(SplatType);
        writer.WriteVector3(Position);

        if (What != Kind.Decal) return;

        writer.WriteFloat(BaseScale);
        writer.WriteVector3(Velocity);
        writer.WriteVector3(Normal);
        writer.WriteColor(Color);
        writer.WriteFloat(Life);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        What = (Kind)reader.ReadByte();
        SplatType = reader.ReadByte();
        Position = reader.ReadVector3();

        if (What != Kind.Decal) return;

        BaseScale = reader.ReadFloat();
        Velocity = reader.ReadVector3();
        Normal = reader.ReadVector3();
        Color = reader.ReadColor();
        Life = reader.ReadFloat();
    }
}