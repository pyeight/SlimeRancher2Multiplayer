using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.LandPlots;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.LandPlots;

[PacketHandler((byte)PacketType.GardenPlant)]
internal sealed class GardenPlantHandler : BasePacketHandler<GardenPlantPacket>
{
    protected override bool Handle(GardenPlantPacket packet, IPEndPoint? _)
    {
        var model = GameState.landPlots[packet.ID];

        if (packet.ActorType == 9)
        {
            model.resourceGrowerDefinition = null;

            if (!model.gameObj) return true;
            var plot = model.gameObj.GetComponentInChildren<LandPlot>();

            HandlingPacket = true;
            plot.DestroyAttached();
            HandlingPacket = false;
        }
        else
        {
            var actor = ActorManager.ActorTypes[packet.ActorType];

            var growers = GameContext.Instance.AutoSaveDirector._saveReferenceTranslation._resourceGrowerTranslation.RawLookupDictionary;

            model.resourceGrowerDefinition = growers._entries.FirstOrDefault(entry => entry.value._primaryResourceType == actor)!.value;

            if (!model.gameObj) return true;
            var garden = model.gameObj.GetComponentInChildren<GardenCatcher>();

            HandlingPacket = true;
            if (garden.CanAccept(actor))
                garden.Plant(actor, true);
            HandlingPacket = false;
        }

        return true;
    }
}