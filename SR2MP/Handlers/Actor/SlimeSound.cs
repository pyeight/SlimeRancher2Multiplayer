using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Shared.Managers;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;
using SR2MP.Patches.Actor;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.SlimeSound)]
internal sealed class SlimeSoundHandler : BasePacketHandler<SlimeSoundPacket>
{
    protected override bool Handle(SlimeSoundPacket packet, IPEndPoint? _)
    {
        if (!ActorManager.Actors.TryGetValue(packet.ActorId.Value, out var model)) return true;

        var actor = model.Cast<ActorModel>();

        if (!actor.TryGetNetworkComponent(out var networkComponent)) return true;

        if (networkComponent.LocallyOwned) return true;

        var audio = networkComponent.GetComponentInChildren<SlimeAudio>();

        if (audio == null) return true;

        var cue = NetworkActorManager.SlimeCue(audio.SlimeSounds, packet.Cue);

        if (cue == null) return true;

        HandlingPacket = true;

        try
        {
            if (packet.Clip != SlimeSoundPacket.AnyClip)
                OnSlimeClipPicked.Forced = packet.Clip;

            audio.Play(cue);
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Failed to play slime sound {packet.Cue} on actor '{packet.ActorId.Value}': {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
            OnSlimeClipPicked.Forced = OnSlimeClipPicked.NotAsked;
        }

        return true;
    }
}