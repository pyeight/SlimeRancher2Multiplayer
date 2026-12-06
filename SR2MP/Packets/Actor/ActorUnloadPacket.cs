using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class ActorUnloadPacket : IPacket
{
    public ActorId ActorId;

    [ClaimsSender]
    public string SenderId = string.Empty;

    /// <summary>
    /// How many times the actor has changed hands
    /// </summary>
    public int Number;

    public PacketType Type => PacketType.ActorUnload;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedUInt(SR2MP.Net.PlayerIndex.SlotOf(SenderId) ?? ushort.MaxValue);
        writer.WritePackedLong(ActorId.Value);
        writer.WritePackedInt(Number);
    }

    public void Deserialise(PacketReader reader)
    {
        SenderId = SR2MP.Net.PlayerIndex.IdOf((ushort)reader.ReadPackedUInt()) ?? string.Empty;
        ActorId = new ActorId(reader.ReadPackedLong());
        Number = reader.ReadPackedInt();
    }
}