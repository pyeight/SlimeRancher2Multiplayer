using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.SlimeFace)]
internal sealed class SlimeFaceHandler : BasePacketHandler<SlimeFacePacket>
{
    protected override bool Handle(SlimeFacePacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)) return true;

        var actor = model.Cast<ActorModel>();

        if (!actor.TryGetNetworkComponent(out var networkComponent)) return true;

        var animator = networkComponent.GetComponentInChildren<SlimeFaceAnimator>();

        if (animator == null) return true;

        HandlingPacket = true;
        try
        {
            animator.SetTrigger(new FaceTriggers.FaceTriggerInfo(string.Empty, packet.TriggerIndex));
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Failed to set slime face {packet.TriggerIndex} on actor '{packet.ActorId.Value}': {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}