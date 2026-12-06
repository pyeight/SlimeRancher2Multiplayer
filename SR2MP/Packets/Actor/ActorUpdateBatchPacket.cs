using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Actor;

internal sealed class ActorUpdateBatchPacket : IPacket
{
    internal const int MaxEntries = 40;
    private const int MaxAccepted = 256;

    [ClaimsSender]
    public string SenderId = string.Empty;
    public List<ActorUpdate> Updates = new();

    public PacketType Type => PacketType.ActorUpdateBatch;
    public PacketReliability Reliability => PacketReliability.Ordered;
    public NetworkChannel Channel => NetworkChannel.ActorUpdate;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedUInt(SR2MP.Net.PlayerIndex.SlotOf(SenderId) ?? ushort.MaxValue);
        writer.WritePackedUInt((uint)Updates.Count);

        foreach (var update in Updates)
        {
            var position = update.Position;
            var rotation = update.Rotation;
            var velocity = update.Velocity;
            SR2MP.Api.Coordinates.Out(ref position, ref rotation, ref velocity);

            writer.WritePackedULong((ulong)update.ActorId.Value);
            writer.WriteVector3(position);
            writer.WritePackedQuaternion(rotation);
            writer.WriteHalf((Half)velocity.x);
            writer.WriteHalf((Half)velocity.y);
            writer.WriteHalf((Half)velocity.z);
        }
    }

    public void Deserialise(PacketReader reader)
    {
        SenderId = SR2MP.Net.PlayerIndex.IdOf((ushort)reader.ReadPackedUInt()) ?? string.Empty;

        var count = (int)reader.ReadPackedUInt();

        if (count is < 0 or > MaxAccepted)
            throw new InvalidDataException($"An actor batch of {count} entries is not one this mod sends.");

        Updates = new List<ActorUpdate>(count);

        for (var i = 0; i < count; i++)
        {
            var id = new Il2CppMonomiPark.SlimeRancher.DataModel.ActorId((long)reader.ReadPackedULong());
            var position = reader.ReadVector3();
            var rotation = reader.ReadPackedQuaternion();
            var velocity = new Vector3((float)reader.ReadHalf(), (float)reader.ReadHalf(), (float)reader.ReadHalf());

            SR2MP.Api.Coordinates.In(ref position, ref rotation, ref velocity);

            Updates.Add(new ActorUpdate
            {
                ActorId = id,
                Position = position,
                Rotation = rotation,
                Velocity = velocity
            });
        }
    }
}
