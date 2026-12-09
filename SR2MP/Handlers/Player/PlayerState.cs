using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Player;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.Player;

[PacketHandler((byte)PacketType.PlayerState, HandlerType.Server)]
internal sealed class ServerPlayerStateHandler : BasePacketHandler<PlayerStatePacket>
{
    protected override bool Handle(PlayerStatePacket packet, IPEndPoint? _)
    {
        PlayerStateManager.Store(packet);

        return false;
    }
}

[PacketHandler((byte)PacketType.PlayerState, HandlerType.Client)]
internal sealed class ClientPlayerStateHandler : BasePacketHandler<PlayerStatePacket>
{
    protected override bool Handle(PlayerStatePacket packet, IPEndPoint? _)
    {
        if (!packet.Restore || !string.Equals(packet.PlayerId, Main.Client.PlayerId, StringComparison.Ordinal))
            return false;

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            PlayerStateManager.Apply(packet);

            if (!packet.InventoryOnly)
                SrLogger.LogMessage($"Restored your last saved state in this world ({packet.Inventory.Count} vacpack slot(s)).");
        });

        return false;
    }
}