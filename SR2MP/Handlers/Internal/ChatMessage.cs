using System.Net;
using SR2MP.Components.UI;
using SR2MP.Net;
using SR2MP.Packets;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.ChatMessage)]
internal sealed class ChatMessageHandler : BasePacketHandler<ChatMessagePacket>
{
    protected override bool Handle(ChatMessagePacket packet, IPEndPoint? clientEp)
    {
        if (IsServerSide && clientEp != null)
        {
            var id = Main.Server.PlayerIdOf(clientEp);

            if (id == null) return false;

            packet.Username = Sanitize.Name(PlayerManager.GetPlayer(id)?.Username);
            packet.Message = Sanitize.Chat(packet.Message);
            packet.MessageType = 0;
            packet.MessageID = $"{id}_{DateTime.UtcNow.Ticks}";

            if (packet.Message.Length == 0) return false;

            SrLogger.LogMessage($"Chat message from {packet.Username}: {packet.Message}",
                $"Chat message from {clientEp} ({packet.Username}): {packet.Message}");
        }
        else
        {
            packet.Message = Sanitize.Chat(packet.Message);
        }

        if (packet.Username == "SYSTEM" && !IsServerSide)
            ChatOverlay.Instance.RegisterSystemMessage(packet.Message, packet.MessageID, packet.MessageType);
        else
            ChatOverlay.Instance.RegisterChatMessage(packet.Message, packet.Username, packet.MessageID);

        return true;
    }
}