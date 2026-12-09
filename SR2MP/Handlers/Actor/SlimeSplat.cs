using System.Net;
using Il2CppMonomiPark.SlimeRancher.DynamicDecals;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Utils;

namespace SR2MP.Handlers.Actor;

[PacketHandler((byte)PacketType.SlimeSplat)]
internal sealed class SlimeSplatHandler : BasePacketHandler<SlimeSplatPacket>
{
    protected override bool Handle(SlimeSplatPacket packet, IPEndPoint? _)
    {
        var actor = SlimeEventTargets.Find(packet.ActorId);

        if (actor == null || actor.LocallyOwned) return true;

        var manager = SceneContext.Instance?.FXDirector?.decalManager;

        if (!manager) return true;

        var type = (DynamicDecalManager.SplatType)packet.SplatType;

        HandlingPacket = true;

        try
        {
            if (packet.What == SlimeSplatPacket.Kind.Decal)
            {
                manager.SpawnSplatDecal(type, packet.Position, packet.BaseScale, packet.Velocity, packet.Normal, packet.Color, packet.Life);
            }
            else
            {
                var spawner = actor.GetComponentInChildren<SplatSpawner>();

                if (spawner) manager.SpawnSplatFXParticles(packet.Position, spawner.colors, type);
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Failed to show the splat of slime '{packet.ActorId.Value}': {ex.Message}");
        }
        finally
        {
            HandlingPacket = false;
        }

        return true;
    }
}