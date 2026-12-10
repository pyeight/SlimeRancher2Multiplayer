using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;

namespace SR2MP.Handlers.GordoSlime;

[PacketHandler((byte)PacketType.InitialGordoSlimes, HandlerType.Client)]
internal sealed class InitialGordoSlimeLoadHandler : BasePacketHandler<InitialGordoSlimesPacket>
{
    protected override bool Handle(InitialGordoSlimesPacket packet, IPEndPoint? _)
    {
        foreach (var entry in packet.GordoSlimes)
        {
            var model = GordoSlimeModels.Fetch(entry.Id, () => GordoSlimeModels.Blank(entry.EatenCount, entry.RequiredEatCount, entry.GordoSlimeType));

            model.GordoEatenCount = entry.EatenCount;
            model.targetCount = entry.RequiredEatCount;

            if (entry.Popped)
            {
                NetworkGordoSlimeManager.MarkPopped(entry.Id);
                NetworkGordoSlimeManager.MarkRewarded(entry.Id);
                NetworkGordoSlimeManager.RaiseBurstEvent(entry.Id);
                NetworkGordoSlimeManager.MarkPoppedInModel(model);
            }

            model.gordoSeen = entry.WasSeen && !entry.Popped;

            NetworkGordoSlimeManager.ApplyState(entry.Id, model);
        }

        return false;
    }
}