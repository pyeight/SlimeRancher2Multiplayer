using SR2MP.Packets.Actor;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Collects actor updates and sends them as one packet
/// </summary>
internal static class ActorUpdateBatcher
{
    private static readonly List<ActorUpdate> Pending = new(ActorUpdateBatchPacket.MaxEntries);

    internal static void Add(ActorUpdate update)
    {
        Pending.Add(update);

        if (Pending.Count >= ActorUpdateBatchPacket.MaxEntries)
            Flush();
    }

    internal static void Flush()
    {
        if (Pending.Count == 0) return;

        if (!Main.Server.IsRunning && !Main.Client.IsConnected)
        {
            Pending.Clear();
            return;
        }

        var packet = new ActorUpdateBatchPacket
        {
            SenderId = LocalID,
            Updates = new List<ActorUpdate>(Pending)
        };

        Pending.Clear();

        Main.SendToAllOrServer(packet);
    }
}