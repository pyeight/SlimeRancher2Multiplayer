using System.Net;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Pedia;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.SlimePedia;

[PacketHandler((byte)PacketType.PediaUnlock)]
internal sealed class SlimePediaUnlockHandler : BasePacketHandler<PediaUnlockPacket>
{
    protected override bool Handle(PediaUnlockPacket packet, IPEndPoint? _)
    {
        var entry = NetworkPediaManager.GetEntry(packet.ID);
        
        if (entry == null)
        {
            SrLogger.LogDebug($"Pedia: no entry called '{packet.ID}' here, so it was not unlocked.");
            return true;
        }

        HandlingPacket = true;
        var director = SceneContext.Instance.PediaDirector;

        if (packet.Popup && director.IsUnlocked(entry))
            director.ShowPopupIfUnlocked(entry);
        else
            director.Unlock(entry, packet.Popup);

        HandlingPacket = false;

        return true;
    }
}