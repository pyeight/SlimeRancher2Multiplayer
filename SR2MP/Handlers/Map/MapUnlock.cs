using System.Net;
using Il2CppMonomiPark.SlimeRancher.Event;
using Il2CppMonomiPark.SlimeRancher.UI.Map;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Utils;
using SR2MP.Packets.World;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.Map;

[PacketHandler(packetType: (byte)PacketType.MapUnlock)]
internal sealed class MapUnlockHandler : BasePacketHandler<MapUnlockPacket>
{
    protected override bool Handle(MapUnlockPacket packet, IPEndPoint? _)
    {
        var node = packet.NodeID;

        if (packet.IsZone)
        {
            MapEvents.Discover(node);
            return true;
        }

        var revealEvent = Resources.FindObjectsOfTypeAll<StaticGameEvent>().FirstOrDefault(e => e._dataKey == node);

        SceneContext.Instance.MapDirector.NotifyZoneUnlocked(revealEvent, false, 0);

        var activator = Resources.FindObjectsOfTypeAll<MapNodeActivator>()
            .FirstOrDefault(a => a._fogRevealEvent._dataKey == node);

        if (activator) activator.StartCoroutine(activator.ActivateHologramAnimation());

        MapEvents.Reveal(node);

        return true;
    }
}