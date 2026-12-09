using System.Net;
using SR2MP.Components.UI;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.Kick, HandlerType.Client)]
internal sealed class KickHandler : BasePacketHandler<KickPacket>
{
    protected override bool Handle(KickPacket packet, IPEndPoint? _)
    {
        var reason = string.IsNullOrWhiteSpace(packet.Reason) ? "No reason given." : packet.Reason;

        SrLogger.LogMessage($"You were removed from the world by the host: {reason}");

        Main.Client.Disconnect();

        ChatOverlay.Instance.RegisterSystemMessage(
            $"The host removed you from the world: {reason}",
            $"SYSTEM_KICKED_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            ChatOverlay.SystemMessageClose);

        ExecuteInTicks(ReturnToMainMenu, 2);

        return false;
    }

    private static void ReturnToMainMenu()
    {
        try
        {
            MenuEUtil.CloseOpenMenu();

            if (inGame)
                SystemContext.Instance.SceneLoader.LoadMainMenuSceneGroup();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Could not return to the main menu after being kicked: {ex}");
        }
    }
}