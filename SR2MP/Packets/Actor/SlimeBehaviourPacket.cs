using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimeBehaviourPacket : IPacket
{
    public ActorId ActorId;

    public sbyte Behaviour;

    public byte State;

    public PacketType Type => PacketType.SlimeBehaviour;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorUpdate;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteSByte(Behaviour);
        writer.WriteByte(State);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Behaviour = reader.ReadSByte();
        State = reader.ReadByte();
    }
}