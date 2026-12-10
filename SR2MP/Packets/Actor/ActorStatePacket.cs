using System.Runtime.InteropServices;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;
using Unity.Mathematics;

namespace SR2MP.Packets.Actor;

[StructLayout(LayoutKind.Auto)]
internal struct ActorStatePacket : IPacket
{
    public ActorId ActorId;

    public float4 Emotions;
    public bool Sleeping;

    public double ResourceProgress;
    public ResourceCycle.State ResourceState;

    public bool Invulnerable;
    public float InvulnerablePeriod;

    public ActorUpdateType UpdateType;

    public readonly PacketType Type => PacketType.ActorState;
    public readonly PacketReliability Reliability => PacketReliability.Reliable;
    public readonly NetworkChannel Channel => NetworkChannel.ActorCritical;

    public readonly void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteEnum(UpdateType);

        switch (UpdateType)
        {
            case ActorUpdateType.Slime:
                writer.WriteHalfFloat4(Emotions);
                writer.WriteBool(Sleeping);
                break;

            case ActorUpdateType.Resource:
                writer.WriteDouble(ResourceProgress);
                writer.WritePackedEnum(ResourceState);
                break;

            case ActorUpdateType.Plort:
                writer.WriteFloat(InvulnerablePeriod);
                writer.WriteBool(Invulnerable);
                break;
        }
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId    = new ActorId(reader.ReadPackedLong());
        UpdateType = reader.ReadEnum<ActorUpdateType>();

        switch (UpdateType)
        {
            case ActorUpdateType.Slime:
                Emotions = reader.ReadHalfFloat4();
                Sleeping = reader.ReadBool();
                break;

            case ActorUpdateType.Resource:
                ResourceProgress = reader.ReadDouble();
                ResourceState    = reader.ReadPackedEnum<ResourceCycle.State>();
                break;

            case ActorUpdateType.Plort:
                InvulnerablePeriod = reader.ReadFloat();
                Invulnerable       = reader.ReadBool();
                break;
        }
    }
}