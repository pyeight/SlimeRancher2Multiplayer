using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class ResourceShakePacket : IPacket
{
    public ActorId ActorId;
    public float Duration;

    public PacketType Type => PacketType.ResourceShake;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteFloat(Duration);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId  = new ActorId(reader.ReadPackedLong());
        Duration = reader.ReadFloat();
    }
}