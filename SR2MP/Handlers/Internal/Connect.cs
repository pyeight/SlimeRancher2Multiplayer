using System.Net;
using SR2MP.Net;
using SR2MP.Packets;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.Connect, HandlerType.Server)]
internal sealed class ConnectHandler : BasePacketHandler<ConnectPacket>
{
    protected override bool Handle(ConnectPacket packet, IPEndPoint? clientEp)
    {
        if (clientEp == null)
            return false;

        var playerId = Main.Server.PlayerIdOf(clientEp);

        if (playerId == null)
            return false;

        SrLogger.LogMessage(
            $"Connect request received with PlayerId: {playerId}",
            $"Connect request from {clientEp} with PlayerId: {playerId}");

        Main.Server.ClientManager.AddClient(clientEp, playerId);

        PlayerIndex.HostJoin(playerId, packet.Username, Main.Server.IsVerified(clientEp));

        var informPacket = new EmptyPacket()
        {
            Type = PacketType.ModSync,
            Reliability = PacketReliability.ReliableOrdered
        };
        Main.Server.SendToClient(informPacket, clientEp);
        return false;
    }
}