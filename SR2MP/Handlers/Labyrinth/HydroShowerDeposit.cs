using System.Net;
using SR2MP.Handlers.Internal;
using SR2MP.Packets.Utils;
using SR2MP.Packets.World;
using SR2MP.Shared.Managers;

namespace SR2MP.Handlers.Labyrinth;

[PacketHandler((byte)PacketType.HydroShowerDeposit)]
internal sealed class HydroShowerDepositHandler : BasePacketHandler<HydroShowerDepositPacket>
{
    protected override bool Handle(HydroShowerDepositPacket packet, IPEndPoint? _)
    {
        NetworkHydroShowerManager.ApplyDeposit(packet);
        return true;
    }
}