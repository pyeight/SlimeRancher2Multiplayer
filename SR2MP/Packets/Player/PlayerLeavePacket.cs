using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Player;

[PickedPerPacket]
internal sealed class PlayerLeavePacket : IPacket
{
    [ClaimsSender]
    public string PlayerId;

    public PacketType Type { get; init; }
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.Important;

    public void Serialise(PacketWriter writer) => writer.WriteStringWithoutSize(PlayerId);

    public void Deserialise(PacketReader reader) => PlayerId = reader.ReadPooledStringOfSize(16)!;
}