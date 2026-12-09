using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimeExplosionPacket : IPacket
{
    public ActorId ActorId;
    public float Radius;
    public float Power;
    public float MinPlayerDamage;
    public float MaxPlayerDamage;
    public bool Ignites;
    public bool WakeSleepingSlimes;

    /// <summary>
    /// The name of the damage source asset
    /// </summary>
    public string DamageSource = string.Empty;

    public PacketType Type => PacketType.SlimeExplosion;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteFloat(Radius);
        writer.WriteFloat(Power);
        writer.WriteFloat(MinPlayerDamage);
        writer.WriteFloat(MaxPlayerDamage);
        writer.WritePackedBool(Ignites);
        writer.WritePackedBool(WakeSleepingSlimes);
        writer.WriteString(DamageSource);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Radius = reader.ReadFloat();
        Power = reader.ReadFloat();
        MinPlayerDamage = reader.ReadFloat();
        MaxPlayerDamage = reader.ReadFloat();
        Ignites = reader.ReadPackedBool();
        WakeSleepingSlimes = reader.ReadPackedBool();
        DamageSource = reader.ReadString() ?? string.Empty;
    }
}

internal sealed class SlimeSpawnEffectPacket : IPacket
{
    internal enum Kind : byte
    {
        TangleBud = 0,
        CrystalSpikesLarge = 1,
        CrystalSpikesSmall = 2
    }

    public ActorId ActorId;
    public Kind What;
    public Vector3 Position;

    /// <summary>
    /// The surface normal for a bud
    /// </summary>
    public Vector3 Normal;

    public PacketType Type => PacketType.SlimeSpawnEffect;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteByte((byte)What);
        writer.WriteVector3(Position);

        if (What == Kind.TangleBud)
            writer.WriteVector3(Normal);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        What = (Kind)reader.ReadByte();
        Position = reader.ReadVector3();

        if (What == Kind.TangleBud)
            Normal = reader.ReadVector3();
    }
}