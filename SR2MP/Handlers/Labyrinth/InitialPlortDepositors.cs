using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Loading;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Labyrinth;

[PacketHandler((byte)PacketType.InitialPlortDepositors, HandlerType.Client)]
internal sealed class InitialPlortDepositorsHandler : BasePacketHandler<InitialPlortDepositorsPacket>
{
    protected override bool Handle(InitialPlortDepositorsPacket packet, IPEndPoint? _)
    {
        HandlingPacket = true;
        try
        {
            foreach (var depositor in packet.Depositors)
            {
                try
                {
                    NetworkPlortDepositorManager.ApplyState(depositor.ID, depositor.AmountDeposited, true);
                }
                catch { /* silence */ }
            }
        }
        finally
        {
            HandlingPacket = false;
        }

        return false;
    }
}
