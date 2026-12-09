using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Labyrinth;

[PacketHandler((byte)PacketType.InitialHydroShowers, HandlerType.Client)]
internal sealed class InitialHydroShowersHandler : BasePacketHandler<InitialHydroShowersPacket>
{
    protected override bool Handle(InitialHydroShowersPacket packet, IPEndPoint? _)
    {
        foreach (var shower in packet.Showers)
        {
            try
            {
                NetworkHydroShowerManager.ApplyState(shower.ID, new HydroShowerState(shower.DepositedAmount, shower.WaterUntil, shower.NextShower));
            }
            catch { /* silence */ }
        }

        return false;
    }
}