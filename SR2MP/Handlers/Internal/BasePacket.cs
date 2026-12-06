using System.Net;
using System.Runtime.CompilerServices;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Internal;

internal static class WorldlessPackets
{
    internal static readonly HashSet<PacketType> Types = new()
    {
        PacketType.Connect,
        PacketType.ConnectionApprove,
        PacketType.ConnectionDeny,
        PacketType.Close,
        PacketType.ResyncRequest,
        PacketType.PlayerJoin,
        PacketType.BroadcastPlayerJoin,
        PacketType.PlayerLeave,
        PacketType.BroadcastPlayerLeave,
        PacketType.ModSync,
        PacketType.ModSyncAck,
        PacketType.PlayerIndex,

        PacketType.ActorTransfer,
        PacketType.ActorUnload,
        PacketType.DroneOwnership,
        PacketType.GardenOwnership
    };
}

internal abstract class BasePacketHandler<T> : IClientPacketHandler, IServerPacketHandler where T : IPacket, new()
{
    public bool IsServerSide { protected get; set; }

    // Do NOT override these! Only the ApiHandler class should be dealing with this!
    public virtual void Handle(PacketReader reader)
    {
        if (!IsServerSide)
            ProcessPacket(reader, null);
    }

    public virtual void Handle(PacketReader reader, IPEndPoint? clientEp)
    {
        if (IsServerSide)
            ProcessPacket(reader, clientEp);
    }

    private void ProcessPacket(PacketReader reader, IPEndPoint? clientEp)
    {
        var packet = reader.ReadPacket<T>();

        if (IsServerSide && clientEp != null)
        {
            var realId = Main.Server.PlayerIdOf(clientEp);

            if (realId == null)
            {
                SrLogger.LogDebug($"Dropped {typeof(T).Name}: {clientEp} has not been let in.");
                return;
            }

            ClaimStamp<T>.Apply(packet, realId);
        }

        if (!WorldlessPackets.Types.Contains(packet.Type) && !GameStateLoaded)
        {
            SrLogger.LogDebug($"Dropped {typeof(T).Name}: no world loaded.");
            return;
        }

        bool shouldSend;

        try
        {
            shouldSend = Handle(packet, clientEp);
        }
        catch (Exception ex)
        {
            HandlingPacket = false;
            SrLogger.LogError($"Packet handler for {typeof(T).Name} threw: {ex}");
            return;
        }

        if (IsServerSide && shouldSend)
            PacketSender.SendToAllExcept(packet, clientEp);
    }

    protected abstract bool Handle(T packet, IPEndPoint? clientEp);
}

internal static class PacketSender
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendPacket<T>(T packet) where T : IPacket
        => Main.Client.SendPacket(packet);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendToAllExcept<T>(T packet, IPEndPoint? excludedEp) where T : IPacket
        => Main.Server.SendToAllExcept(packet, excludedEp);
}