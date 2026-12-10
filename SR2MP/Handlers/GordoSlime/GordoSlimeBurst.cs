using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.GordoSlime;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.GordoSlime;

[PacketHandler((byte)PacketType.GordoSlimeBurst)]
internal sealed class GordoSlimeBurstHandler : BasePacketHandler<GordoSlimeBurstPacket>
{
    private const int DefaultTarget = 50;

    protected override bool Handle(GordoSlimeBurstPacket packet, IPEndPoint? _)
    {
        var model = GordoSlimeModels.Fetch(packet.ID, () => GordoSlimeModels.Blank(0, DefaultTarget));

        NetworkGordoSlimeManager.MarkPopped(packet.ID);
        NetworkGordoSlimeManager.MarkRewarded(packet.ID);

        model.GordoEatenCount = model.targetCount;

        HandlingPacket = true;

        try
        {
            if (model.gameObj)
                NetworkGordoSlimeManager.Burst(model.gameObj!.GetComponent<GordoEat>());
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not play the burst of Gordo {packet.ID}: {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        NetworkGordoSlimeManager.RaiseBurstEvent(packet.ID);
        NetworkGordoSlimeManager.MarkPoppedInModel(model);

        model.gordoSeen = false;

        return true;
    }
}