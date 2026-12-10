using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Upgrade;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Session;

namespace SR2MP.Handlers.Refinery;

[PacketHandler((byte)PacketType.ComponentAdd)]
internal sealed class UpgradeComponentUpdateHandler : BasePacketHandler<UpgradeComponentPacket>
{
    protected override bool Handle(UpgradeComponentPacket packet, IPEndPoint? _)
    {
        if (SessionSettings.SeparateUpgrades) return false;

        var model = GameState.PlayerModel.UpgradeComponentsModel;

        var comp = model._upgradeComponentList.items._items.FirstOrDefault(x => x._referenceId == packet.ComponentId);
        if (comp == null)
            return false;

        HandlingPacket = true;

        var count = model._ownedComponents.ContainsKey(comp) ? model._ownedComponents[comp] + packet.Count : packet.Count;

        model._ownedComponents[comp] = count;
        model.OwnedComponentsChanged?.Invoke(comp, count);
        model.NotifyParticipants();

        HandlingPacket = false;

        return true;
    }
}
