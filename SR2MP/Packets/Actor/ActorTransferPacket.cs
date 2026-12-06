using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class ActorTransferPacket : IPacket
{
    public ActorId ActorId;
    [ClaimsSender]
    public string OwnerId;

    /// <summary>
    /// How many times the actor has changed hands, see <see cref="SR2MP.Shared.Managers.OwnerLedger{TKey}"/>
    /// </summary>
    public int Number;

    public PacketType Type => PacketType.ActorTransfer;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.ActorCritical;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedLong(ActorId.Value);
        writer.WriteStringWithoutSize(OwnerId);
        writer.WritePackedInt(Number);
    }

    public void Deserialise(PacketReader reader)
    {
        ActorId = new ActorId(reader.ReadPackedLong());
        OwnerId = reader.ReadPooledStringOfSize(16)!;
        Number = reader.ReadPackedInt();
    }
}