using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Loading;

internal partial class InitialActorsPacket : IPacket
{
    public double WorldTime;
    public long StartingActorID;
    public List<ActorBase> Actors = new();

    public PacketType Type => PacketType.InitialActors;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    private static ActorBase ReadActor(PacketReader reader)
    {
        var read = Create(reader.ReadEnum<ActorType>());

        read.Deserialise(reader);

        return read;
    }

    public void Serialise(PacketWriter output)
    {
        output.WriteDouble(WorldTime);
        output.WritePackedLong(StartingActorID);
        output.WriteList(Actors, PacketWriterDels.NetObject<ActorBase>.Writer);
    }

    public void Deserialise(PacketReader input)
    {
        WorldTime = input.ReadDouble();
        StartingActorID = input.ReadPackedLong();
        Actors = input.ReadList<ActorBase>(ReadActor)!;
    }
}