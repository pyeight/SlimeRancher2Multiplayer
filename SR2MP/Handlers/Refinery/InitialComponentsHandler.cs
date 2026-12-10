using System.Collections;
using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Session;

namespace SR2MP.Handlers.Refinery;

[PacketHandler((byte)PacketType.InitialComponents, HandlerType.Client)]
internal sealed class InitialComponentsHandler : BasePacketHandler<InitialComponentsPacket>
{
    protected override bool Handle(InitialComponentsPacket packet, IPEndPoint? _)
    {
        if (SessionSettings.SeparateUpgrades) return false;

        StartCoroutine(InitializeComponents(packet));
        return false;
    }

    private static IEnumerator InitializeComponents(InitialComponentsPacket packet)
    {
        yield return null;
        var model = GameState.PlayerModel.UpgradeComponentsModel;

        foreach (var (componentId, count) in packet.Items)
        {
            var comp = model._upgradeComponentList.items._items.FirstOrDefault(x => x._referenceId == componentId);

            if (comp == null) continue;

            if (model._ownedComponents.ContainsKey(comp) && model._ownedComponents[comp] >= count) continue;

            model._ownedComponents[comp] = count;
            model.OwnedComponentsChanged?.Invoke(comp, count);
        }

        model.NotifyParticipants();
    }
}