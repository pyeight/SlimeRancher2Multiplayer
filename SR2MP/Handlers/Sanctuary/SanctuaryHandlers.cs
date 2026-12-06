using System.Net;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Sanctuary;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Sanctuary;

[PacketHandler((byte)PacketType.SanctuaryThemeUnlock)]
internal sealed class SanctuaryThemeUnlockHandler : BasePacketHandler<SanctuaryThemeUnlockPacket>
{
    protected override bool Handle(SanctuaryThemeUnlockPacket packet, IPEndPoint? _)
    {
        var inventory = NetworkSanctuaryManager.Inventory;
        var theme     = NetworkSanctuaryManager.Find(packet.ThemeId);

        if (inventory == null || theme == null) return true;

        HandlingPacket = true;

        try
        {
            inventory.SetThemeOwned(theme);
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}

[PacketHandler((byte)PacketType.SanctuaryRoomTheme)]
internal sealed class SanctuaryRoomThemeHandler : BasePacketHandler<SanctuaryRoomThemePacket>
{
    protected override bool Handle(SanctuaryRoomThemePacket packet, IPEndPoint? _)
    {
        SanctuaryRooms.Apply(packet.RoomId, packet.ThemeId);

        return true;
    }
}

[PacketHandler((byte)PacketType.InitialSanctuary, HandlerType.Client)]
internal sealed class InitialSanctuaryHandler : BasePacketHandler<InitialSanctuaryPacket>
{
    protected override bool Handle(InitialSanctuaryPacket packet, IPEndPoint? _)
    {
        var inventory = NetworkSanctuaryManager.Inventory;

        HandlingPacket = true;

        try
        {
            if (inventory != null)
            {
                foreach (var id in packet.OwnedThemes)
                {
                    var theme = id == null ? null : NetworkSanctuaryManager.Find(id);

                    if (theme != null) inventory.SetThemeOwned(theme);
                }
            }
        }
        finally
        {
            HandlingPacket = false;
        }

        foreach (var (room, theme) in packet.Rooms)
            SanctuaryRooms.Apply(room, theme);

        return false;
    }
}

internal static class SanctuaryRooms
{
    /// <summary>
    /// Applies a style to a room, or its model when it isn't loaded
    /// </summary>
    internal static void Apply(string roomId, string themeId)
    {
        var theme = NetworkSanctuaryManager.Find(themeId);

        if (theme == null) return;

        HandlingPacket = true;

        try
        {
            var controller = NetworkSanctuaryManager.FindRoom(roomId);

            if (controller != null)
            {
                controller.SetTheme(theme);
            }
            else if (GameState != null && GameState.sanctuaryRooms.TryGetValue(roomId, out var model) && model != null)
            {
                model.SetTheme(theme);
            }
        }
        finally
        {
            HandlingPacket = false;
        }
    }
}