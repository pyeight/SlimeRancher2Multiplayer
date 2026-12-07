using System.Net;
using Il2CppMonomiPark.SlimeRancher.Economy;
using SR2MP.Api;
using SR2MP.Components.Player;
using SR2MP.Components.UI;
using SR2MP.Handlers.Actor;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Player;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Session;

namespace SR2MP.Handlers.Internal;

[PacketHandler((byte)PacketType.ConnectionApprove, HandlerType.Client)]
internal sealed class ConnectionApproveHandler : BasePacketHandler<ConnectionApprovePacket>
{
    protected override bool Handle(ConnectionApprovePacket packet, IPEndPoint? _)
    {
        if (packet.InitialJoin)
        {
            LeaveOwnThingsBehind();

            var joinPacket = new PlayerJoinPacket
            {
                Type = PacketType.PlayerJoin,
                PlayerId = packet.PlayerId,
                PlayerName = Main.Username
            };

            PacketSender.SendPacket(joinPacket);

            // SR2MPClient.StartHeartbeat();
            Main.Client.NotifyConnected();

            SrLogger.LogMessage($"Connection acknowledged by server! (PlayerId: {packet.PlayerId})");
            ChatOverlay.Instance.RegisterSystemMessage(
                "You joined the world!",
                $"SYSTEM_JOIN_HOST_{packet.PlayerId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                ChatOverlay.SystemMessageConnect);

            CheatsEnabled = packet.AllowCheats;

            // todo: resync players too
            foreach (var (id, username) in packet.OtherPlayers)
                AddPlayerObject(id, username);
        }

        SessionSettings.AdoptFromHost(packet.VoiceProximity, packet.SeparateUpgrades);

        HandlingPacket = true;
        SceneContext.Instance.PlayerState._model.SetCurrency(GameContext.Instance.LookupDirector._currencyList[0].Cast<ICurrency>(), packet.Money);
        SceneContext.Instance.PlayerState._model.SetCurrency(GameContext.Instance.LookupDirector._currencyList[1].Cast<ICurrency>(), packet.RainbowMoney);
        HandlingPacket = false;

        foreach (var data in packet.NetData)
        {
            ApiHandlers.SetNetId(data.ModId, data.NetId);
        }

        ApiHandlers.RefreshPacketMapping();

        return false;
    }

    private static void LeaveOwnThingsBehind()
    {
        try
        {
            PlayerStateManager.EmptyInventory();

            NetworkGardenManager.OnJoined();

            ActorsLoadHandler.ClearOwnActors();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Could not clear out the client's own world: {ex}");
        }
    }

    private static void AddPlayerObject(string id, string name)
    {
        var playerObject = Object.Instantiate(PlayerPrefab).GetComponent<NetworkPlayer>();
        playerObject.gameObject.SetActive(true);
        playerObject.ID = id;
        playerObject.gameObject.name = id;
        PlayerObjects.Add(id, playerObject.gameObject);
        PlayerManager.AddPlayer(id).Username = name;
        Object.DontDestroyOnLoad(playerObject);
    }
}