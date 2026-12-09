using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimeTimersPacket : IPacket
{
    internal struct Timer : INetObject
    {
        /// <summary>
        /// The behaviour the timer belongs to, or -1 for the plexer itself
        /// </summary>
        public sbyte Behaviour;

        /// <summary>
        /// Which of that component's timers, by position
        /// </summary>
        public byte Field;

        /// <summary>
        /// 0 = real time, 1 = world time
        /// </summary>
        public byte Clock;

        public float Remaining;

        public readonly void Serialise(PacketWriter writer)
        {
            writer.WriteSByte(Behaviour);
            writer.WriteByte(Field);
            writer.WriteByte(Clock);
            writer.WriteFloat(Remaining);
        }

        public void Deserialise(PacketReader reader)
        {
            Behaviour = reader.ReadSByte();
            Field = reader.ReadByte();
            Clock = reader.ReadByte();
            Remaining = reader.ReadFloat();
        }
    }

    public ActorId ActorId;
    public List<Timer> Timers = new();

    public PacketType Type => PacketType.SlimeTimers;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorUpdate;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteList(Timers, PacketWriterDels.NetObject<Timer>.Writer);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Timers = reader.ReadList(PacketReaderDels.NetObject<Timer>.Reader)!;
    }
}