using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;
using Unity.Mathematics;

namespace SR2MP.Packets.Actor;

internal struct ActorSpawnPacket : IPacket
{
    [ClaimsSender]
    public string OwnerId;
    
    public ActorId ActorId;
    public Quaternion Rotation;
    public Vector3 Position;

    public int ActorType;
    public byte SceneGroup;
    
    public float4 Emotions;
    public bool Sleeping;
    public SlimeAppearance.AppearanceSaveSet PrimaryAppearance;
    public SlimeAppearance.AppearanceSaveSet SecondaryAppearance;
    public byte Radiancy;

    public byte MaterialIndex;

    public double ChargeupTime;

    public byte SpawnType;

    public readonly PacketType Type => PacketType.ActorSpawn;
    public readonly PacketReliability Reliability => PacketReliability.Reliable;
    public readonly NetworkChannel Channel => NetworkChannel.ActorCritical;

    public readonly void Serialise(PacketWriter writer)
    {
        var position = Position;
        var rotation = Rotation;
        SR2MP.Api.Coordinates.Out(ref position, ref rotation);

        writer.WritePackedLong(ActorId.Value);
        writer.WriteVector3(position);
        writer.WritePackedQuaternion(rotation);
        writer.WritePackedInt(ActorType);
        writer.WriteByte(SceneGroup);
        writer.WriteByte(SpawnType);

        switch (SpawnType)
        {
            case (byte)ActorSpawnType.Slime:
                writer.WriteHalfFloat4(Emotions);
                writer.WriteBool(Sleeping);
                writer.WritePackedEnum(PrimaryAppearance);
                writer.WritePackedEnum(SecondaryAppearance);
                writer.WriteByte(Radiancy);
                break;

            case (byte)ActorSpawnType.Sprinkle:
                writer.WriteByte(MaterialIndex);
                break;

            case (byte)ActorSpawnType.Gadget:
                writer.WriteDouble(ChargeupTime);
                break;
        }

        writer.WriteStringWithoutSize(OwnerId);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Position = reader.ReadVector3();
        Rotation = reader.ReadPackedQuaternion();
        SR2MP.Api.Coordinates.In(ref Position, ref Rotation);
        ActorType = reader.ReadPackedInt();
        SceneGroup = reader.ReadByte();
        SpawnType = reader.ReadByte();

        switch (SpawnType)
        {
            case (byte)ActorSpawnType.Slime:
                Emotions = reader.ReadHalfFloat4();
                Sleeping = reader.ReadBool();
                PrimaryAppearance = reader.ReadPackedEnum<SlimeAppearance.AppearanceSaveSet>();
                SecondaryAppearance = reader.ReadPackedEnum<SlimeAppearance.AppearanceSaveSet>();
                Radiancy = reader.ReadByte();
                break;

            case (byte)ActorSpawnType.Sprinkle:
                MaterialIndex = reader.ReadByte();
                break;

            case (byte)ActorSpawnType.Gadget:
                ChargeupTime = reader.ReadDouble();
                break;
        }

        OwnerId = reader.ReadPooledStringOfSize(16)!;
    }
}