using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimePropsPacket : IPacket
{
    internal enum Kind : byte
    {
        Vine,
        Tentacle,
        GrowthTentacle,
        PortalIn,
        PortalOut
    }

    internal sealed class Prop
    {
        public Kind What;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public Vector3 Scale = Vector3.one;
        public long TargetId;
    }

    private const int Limit = 8;

    public ActorId ActorId;
    public List<Prop> Props = new();

    public PacketType Type => PacketType.SlimeProps;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorUpdate;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteByte((byte)Props.Count);

        foreach (var prop in Props)
        {
            writer.WriteByte((byte)prop.What);
            writer.WriteVector3(prop.Position);
            writer.WriteQuaternion(prop.Rotation);
            writer.WriteVector3(prop.Scale);
            writer.WritePackedLong(prop.TargetId);
        }
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Props = new List<Prop>();

        var count = Math.Min((int)reader.ReadByte(), Limit);

        for (var i = 0; i < count; i++)
        {
            Props.Add(new Prop
            {
                What = (Kind)reader.ReadByte(),
                Position = reader.ReadVector3(),
                Rotation = reader.ReadQuaternion(),
                Scale = reader.ReadVector3(),
                TargetId = reader.ReadPackedLong()
            });
        }
    }
}

internal sealed class SlimeBurstPacket : IPacket
{
    internal enum Kind : byte
    {
        Daze,
        Roar
    }

    public ActorId ActorId;
    public Kind What;

    public PacketType Type => PacketType.SlimeBurst;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteByte((byte)What);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        What = (Kind)reader.ReadByte();
    }
}