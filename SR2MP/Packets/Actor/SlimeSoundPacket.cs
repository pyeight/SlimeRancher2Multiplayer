using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class SlimeSoundPacket : IPacket
{
    public ActorId ActorId;
    public byte Cue;

    /// <summary>
    /// Which of the cue's clips the owner heard, or <see cref="AnyClip"/>
    /// </summary>
    public byte Clip = AnyClip;

    public const byte AnyClip = byte.MaxValue;

    public PacketType Type => PacketType.SlimeSound;
    public PacketReliability Reliability => PacketReliability.Unreliable;
    public NetworkChannel Channel => NetworkChannel.ActorUpdate;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteByte(Cue);
        writer.WriteByte(Clip);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        Cue = reader.ReadByte();
        Clip = reader.ReadByte();
    }
}