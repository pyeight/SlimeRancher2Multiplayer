using System.Collections.Concurrent;
using System.Net;
using System.Text;
using JetBrains.Annotations;
using Lattice.Configuration;
using Lattice.Joining;
using Lattice.Online;
using SR2MP.Api;
using SR2MP.Components.UI;
using SR2MP.Net;
using SR2MP.Packets;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Player;
using SR2MP.Packets.Utils;
using SR2MP.Server.Managers;
using SR2MP.Server.Models;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Session;
using SR2MP.Shared.Utils;
using LConnection = Lattice.Server.NetConnection;
using LServer = Lattice.Server.NetServer;

namespace SR2MP.Server;

/// <summary>
/// Provides the host's interface.
/// </summary>
public sealed class SR2MPServer
{
    internal readonly ClientManager ClientManager;
    internal readonly ReSyncManager ReSyncManager;

    private readonly ConcurrentDictionary<IPEndPoint, LConnection> connections = new();
    private readonly ConcurrentDictionary<IPEndPoint, string> idsByEndpoint = new();
    private readonly ConcurrentDictionary<IPEndPoint, bool> verifiedByEndpoint = new();

    private LServer? net;
    private HandlerTable? table;
    private HostedSession? hosted;
    private NetworkConfiguration? configuration;
    private bool subscribedToQuitting;

    // Just here so that the port is viewable.

    /// <summary>
    /// Gets or sets a value that denotes the server's port.
    /// </summary>
    public int Port { get; private set; }

    /// <summary>
    /// Gets or sets a value that denotes the host player's player ID.
    /// </summary>
    public string PlayerId { get; private set; } = string.Empty;

    /// <summary>
    /// An event that is invoked when the server connects.
    /// </summary>
    public event Action? OnServerStarted;

    /// <summary>
    /// Gets the number of clients currently connected.
    /// </summary>
    public int GetClientCount => ClientManager.ClientCount;

    /// <summary>
    /// Gets a value indicating the running status of the server.
    /// </summary>
    public bool IsRunning => net is { IsRunning: true };

    /// <summary>
    /// Raised when the online service gave the session a different join code
    /// </summary>
    internal event Action<string>? CodeChanged;

    /// <summary>
    /// Raised when the online service erased this install while the world was published
    /// </summary>
    internal event Action? Revoked;

    /// <summary>
    /// The session as the online service sees it, once it has been published
    /// </summary>
    internal HostedSession? Hosted => hosted;

    internal SR2MPServer()
    {
        ClientManager = new ClientManager();
        ReSyncManager = new ReSyncManager();

        ClientManager.OnClientRemoved += OnClientRemoved;
    }

    internal void Start(int port, bool enableIPv6) => Start(port, port, enableIPv6);

    internal void Start(int firstPort, int lastPort, bool enableIPv6)
    {
        if (Main.Client.IsConnected)
        {
            SrLogger.LogWarning("You are already connected to a server, restart your game to host your own server");
            return;
        }

        if (IsRunning)
        {
            SrLogger.LogMessage("Server is already running!");
            return;
        }

        try
        {
            PlayerId = DevMode ? "PLAYER_TEST_MODE" : PlayerIds.HostId;

            PlayerIndex.StartAsHost(PlayerId, Main.RawUsername);

            configuration = LatticeLink.Configuration(MultiplayerSession.HostPassword);
            configuration.EnableIPv6 = enableIPv6;

            table = new HandlerTable(true, Main.Core);
            net = new LServer(configuration);

            LatticeLink.Attach(net, table);

            net.OnConnectionRequested += OnConnectionRequested;
            net.OnClientConnected += OnTransportConnected;
            net.OnClientDisconnected += OnTransportDisconnected;

            if (!subscribedToQuitting)
            {
                subscribedToQuitting = true;
                Application.quitting += new Action(Close);
            }

            net.Start(firstPort, lastPort);
            Port = net.Port;

            InvokeServerStarted();
            ChatOverlay.Instance.RegisterSystemMessage(
                "The world is now open to others!",
                $"SYSTEM_HOST_START_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                ChatOverlay.SystemMessageConnect
            );
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to start server: {ex}");

            net?.Dispose();
            net = null;
        }
    }

    /// <summary>
    /// Makes the running server reachable from outside
    /// </summary>
    /// <param name="name"> What the session is called in the list </param>
    /// <param name="listed"> Whether it's shown in the server browser </param>
    /// <param name="mapPort"> Whether to ask the router to forward the port </param>
    /// <param name="tunnel"> A public address that reaches this server, like a tunnel </param>
    internal async Task<(string? Code, string? Error)> PublishAsync(string name, bool listed, bool mapPort, IPEndPoint? tunnel)
    {
        if (net == null || configuration == null) return (null, "The server is not running");

        if (hosted != null) return (hosted.Code, null);

        try
        {
            var options = new SessionOptions
            {
                Configuration = configuration,
                Directory = OnlineLink.Directory,
                MapPort = mapPort,
                AskWhatTheWorldSees = false,
                PlayerCount = () => ClientManager.ClientCount + 1,
                Listing = new SessionListing
                {
                    Name = name,
                    Listed = listed,
                    Passworded = MultiplayerSession.HostPassword.Length > 0,
                    HideAddress = MultiplayerSession.HideAddress,
                    GameVersion = BuildInfo.ExactGameVersion
                }
            };

            if (tunnel != null)
                options.ExtraCandidates.Add(JoinTarget.Direct(tunnel));

            var session = await Session.Publish(net, options);

            session.CodeChanged += code => CodeChanged?.Invoke(code);
            session.Revoked += () => Revoked?.Invoke();

            hosted = session;

            return session.Code.Length > 0
                ? (session.Code, null)
                : (null, OnlineLink.Directory.LastError.Length > 0 ? OnlineLink.Directory.LastError : "The online service did not give a join code.");
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not publish the session: {ex.Message}");

            return (null, "The online service could not be reached");
        }
    }

    /// <summary>
    /// Changes the password while the world is open
    /// </summary>
    internal void SetPassword(string password)
    {
        if (configuration == null) return;

        configuration.Encryption = password.Length > 0 ? EncryptionMode.Authenticated : EncryptionMode.Opportunistic;
        configuration.SharedSecret = password;

        if (hosted == null) return;

        hosted.Passworded = password.Length > 0;
        hosted.CheckInNow();
    }

    /// <summary>
    /// Changes the name the session is listed under
    /// </summary>
    internal void SetName(string name)
    {
        if (hosted == null) return;

        hosted.Name = name;
        hosted.CheckInNow();
    }

    /// <summary>
    /// Shows or hides the session in the server browser
    /// </summary>
    internal void SetListed(bool listed)
    {
        if (hosted == null) return;

        hosted.Listed = listed;
        hosted.CheckInNow();
    }
    
    /// <summary>
    /// Has the session notice a change on the service
    /// </summary>
    internal void CheckInNow() => hosted?.CheckInNow();

    /// <summary>
    /// Takes the world off the online service, it stays open for direct connections
    /// </summary>
    internal void GoOffline()
    {
        var session = hosted;

        hosted = null;
        session?.Withdraw();
    }

    private void InvokeServerStarted()
    {
        var subscribers = OnServerStarted;

        if (subscribers == null)
            return;

        foreach (var subscriber in subscribers.GetInvocationList())
        {
            try
            {
                ((Action)subscriber).Invoke();
            }
            catch (Exception ex)
            {
                var method = subscriber.Method;
                SrLogger.LogError($"OnServerStarted subscriber {method.DeclaringType?.FullName}.{method.Name} failed: {ex}");
            }
        }
    }

    /// <summary>
    /// Decides who a connecting player is
    /// </summary>
    private void OnConnectionRequested(Lattice.Server.ConnectionRequest request)
    {
        var payload = Encoding.UTF8.GetString(request.Payload);

        if (!payload.StartsWith("i:", StringComparison.Ordinal) && payload.Length is >= 16 and <= 64)
        {
            var session = hosted;

            if (session?.Directory is not OnlineDirectory online)
            {
                request.Deny("This host is not on the online service yet. Try again in a moment.");
                return;
            }

            request.Defer();

            var ticket = payload;
            var code = session.Code;
            var token = session.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    var id = await online.RedeemTicket(code, token, ticket);

                    if (id == null)
                    {
                        request.Deny("The online service did not recognise this player.");
                        return;
                    }

                    Accept(request, id, true);
                }
                catch (Exception ex)
                {
                    SrLogger.LogError($"Could not check a player's ticket: {ex.Message}");
                    request.Deny("The host could not check who is joining.");
                }
            });

            return;
        }

        if (payload.StartsWith("i:", StringComparison.Ordinal) && payload.Length >= 10)
        {
            Accept(request, PlayerIds.DeriveOffline(payload[2..]), false);
            return;
        }

        request.Deny("The host did not get an identity from you.");
    }

    private void Accept(Lattice.Server.ConnectionRequest request, string playerId, bool verified)
    {
        foreach (var (endpoint, id) in idsByEndpoint)
        {
            if (id != playerId || endpoint.Equals(request.EndPoint)) continue;

            if (connections.TryGetValue(endpoint, out var stale))
                net?.Kick(stale, "You joined again from somewhere else.");
        }

        idsByEndpoint[request.EndPoint] = playerId;
        verifiedByEndpoint[request.EndPoint] = verified;

        request.Approve(Encoding.UTF8.GetBytes(playerId));
    }

    /// <summary>
    /// The id the connection at an endpoint was given, or null if it has not been let in
    /// </summary>
    internal string? PlayerIdOf(IPEndPoint endpoint) => idsByEndpoint.TryGetValue(endpoint, out var id) ? id : null;

    /// <summary>
    /// Whether the online service vouched for the connection at an endpoint
    /// </summary>
    internal bool IsVerified(IPEndPoint endpoint) => verifiedByEndpoint.TryGetValue(endpoint, out var verified) && verified;

    private void OnTransportConnected(LConnection connection) => connections[connection.EndPoint] = connection;

    private void OnTransportDisconnected(LConnection connection, Lattice.DisconnectReason reason)
    {
        connections.TryRemove(connection.EndPoint, out _);
        idsByEndpoint.TryRemove(connection.EndPoint, out _);
        verifiedByEndpoint.TryRemove(connection.EndPoint, out _);

        ClientManager.RemoveClient(connection.EndPoint);
    }

    private void OnClientRemoved(ClientInfo client)
        => MainThreadDispatcher.Instance.Enqueue(() => HandleClientRemoved(client));

    private void HandleClientRemoved(ClientInfo client)
    {
        var playerId = client.PlayerId;
        
        var player = PlayerManager.GetPlayer(playerId);
        if (player == null) return;

        PlayerManager.RemovePlayer(playerId);

        if (PlayerObjects.TryGetValue(playerId, out var playerObj))
        {
            if (playerObj)
                Object.Destroy(playerObj);
            
            PlayerObjects.Remove(playerId);
        }

        PlayerIndex.HostLeave(playerId);

        var leavePacket = new PlayerLeavePacket
        {
            Type = PacketType.BroadcastPlayerLeave,
            PlayerId = playerId
        };

        SendToAll(leavePacket);

        SrLogger.LogMessage($"Player {playerId} left the server");

        var leaveChatPacket = new ChatMessagePacket
        {
            Username = "SYSTEM",
            Message = $"{player.Username} left the world!",
            MessageID = $"SYSTEM_LEAVE_{playerId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            MessageType = ChatOverlay.SystemMessageDisconnect
        };
        SendToAll(leaveChatPacket);

        ChatOverlay.Instance.RegisterSystemMessage(
            $"{player.Username} left the world!",
            $"SYSTEM_LEAVE_HOST_{playerId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            ChatOverlay.SystemMessageDisconnect
        );
        
        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            ActorManager.AssignOwnershipOfUnowned();
            NetworkDroneManager.AssignOwnershipOfUnowned();
            NetworkGardenManager.AssignOwnershipOfUnowned();
        });
    }

    /// <summary>
    /// Removes a player from the world
    /// </summary>
    internal bool Kick(string playerId, string reason = "")
    {
        if (!IsRunning)
            return false;

        ClientInfo? target = null;

        foreach (var client in ClientManager.GetAllClients())
        {
            if (!string.Equals(client.PlayerId, playerId, StringComparison.Ordinal))
                continue;

            target = client;
            break;
        }

        if (target == null)
        {
            SrLogger.LogWarning($"Cannot kick {playerId}: no connected player with that id.");
            return false;
        }

        var username = PlayerManager.GetPlayer(playerId)?.Username ?? playerId;

        SendToClient(new KickPacket { Reason = reason }, target.EndPoint);
        net?.Flush();

        ClientManager.RemoveClient(target.EndPoint);

        if (connections.TryGetValue(target.EndPoint, out var connection))
            net?.Kick(connection, reason);

        var kickChatPacket = new ChatMessagePacket
        {
            Username = "SYSTEM",
            Message = $"{username} was removed from the world!",
            MessageID = $"SYSTEM_KICK_{playerId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            MessageType = ChatOverlay.SystemMessageDisconnect
        };

        SendToAll(kickChatPacket);

        ChatOverlay.Instance.RegisterSystemMessage(
            $"{username} was removed from the world!",
            $"SYSTEM_KICK_HOST_{playerId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            ChatOverlay.SystemMessageDisconnect);

        SrLogger.LogMessage($"Kicked {username} ({playerId}){(string.IsNullOrWhiteSpace(reason) ? string.Empty : $": {reason}")}");

        return true;
    }

    internal void Close()
    {
        if (!IsRunning)
            return;

        var closeChatMessage = new ChatMessagePacket
        {
            Username = "SYSTEM",
            Message = "Server closed!",
            MessageID = $"SYSTEM_CLOSE_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            MessageType = ChatOverlay.SystemMessageClose
        };
        SendToAll(closeChatMessage);

        ChatOverlay.Instance.ClearChatMessages();
        ChatOverlay.Instance.RegisterSystemMessage("You closed the server!", $"SYSTEM_CLOSE_SERVER_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", ChatOverlay.SystemMessageClose);

        try
        {
            var closePacket = new ClosePacket();

            try
            {
                SendToAll(closePacket);
                net?.Flush();
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Failed to broadcast server close: {ex}");
            }

            foreach (var player in PlayerManager.GetAllPlayers())
            {
                var playerId = player.PlayerId;
                if (!PlayerObjects.TryGetValue(playerId, out var playerObject))
                    continue;

                if (playerObject != null)
                {
                    Object.Destroy(playerObject);
                    SrLogger.LogPacketSize($"Destroyed player object for {playerId}");
                }
                PlayerObjects.Remove(playerId);
            }

            ClientManager.Clear();
            PlayerManager.Clear();
            PlayerIndex.Clear();
            NetworkActorManager.Owners.Clear();
            NetworkDroneManager.Owners.Clear();

            var session = hosted;

            hosted = null;

            if (session != null)
                session.Dispose();
            else
                net?.Close("The host closed the world.");

            net = null;
            connections.Clear();
            idsByEndpoint.Clear();
            verifiedByEndpoint.Clear();

            ApiHandlers.ClearNetIds();

            SrLogger.LogMessage("Server closed");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error during server shutdown: {ex}");
        }
    }

    [ThreadStatic]
    private static List<LConnection>? recipients;

    private void Transmit<TPacket>(TPacket packet, IPEndPoint endPoint) where TPacket : Lattice.Packets.IPacket
    {
        if (net == null || !connections.TryGetValue(endPoint, out var connection)) return;

        try
        {
            net.SendTo(connection, packet);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to send packet to client {endPoint}: {ex}");
        }
    }

    private void Broadcast<TPacket>(TPacket packet, IPEndPoint? excluded) where TPacket : Lattice.Packets.IPacket
    {
        if (net == null) return;

        var list = recipients ??= new List<LConnection>();

        list.Clear();

        foreach (var client in ClientManager.GetAllClients())
        {
            if (client.EndPoint.Equals(excluded)) continue;

            if (connections.TryGetValue(client.EndPoint, out var connection))
                list.Add(connection);
        }

        if (list.Count == 0) return;

        try
        {
            net.SendTo(list, packet);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to broadcast packet: {ex}");
        }
        finally
        {
            list.Clear();
        }
    }

    /// <summary>
    /// Sends a native Lattice packet to every connection
    /// </summary>
    internal void SendNative(Lattice.Packets.IPacket packet) => net?.SendToAll(packet);

    internal void SendToClient<T>(T packet, IPEndPoint endPoint) where T : IPacket
        => Transmit(new Outgoing<T>(packet), endPoint);

    /// <summary>
    /// Sends a custom packet to a specific client endpoint.
    /// </summary>
    /// <typeparam name="T">The type of the custom packet to send.</typeparam>
    /// <param name="data">The packet data to send.</param>
    /// <param name="endPoint">The endpoint of the client to receive the packet.</param>
    [PublicApi]
    public void SendDataToClient<T>(T data, IPEndPoint endPoint) where T : ICustomPacket
    {
        if (OutgoingCustom<T>.TryCreate(data, out var packet))
            Transmit(packet, endPoint);
    }

    /// <summary>
    /// Sends a custom packet to a specific client.
    /// </summary>
    /// <typeparam name="T">The type of the custom packet to send.</typeparam>
    /// <param name="data">The packet data to send.</param>
    /// <param name="client">The client info of the recipient.</param>
    [PublicApi]
    public void SendDataToClient<T>(T data, ClientInfo client) where T : ICustomPacket
        => SendDataToClient(data, client.EndPoint);

    internal void SendToAll<T>(T packet) where T : IPacket
        => Broadcast(new Outgoing<T>(packet), null);

    /// <summary>
    /// Broadcasts a custom packet to all connected clients.
    /// </summary>
    /// <typeparam name="T">The type of the custom packet to send.</typeparam>
    /// <param name="data">The packet data to send.</param>
    [PublicApi]
    public void SendDataToAll<T>(T data) where T : ICustomPacket
        => SendDataToAllExcept(data, null);

    /// <summary>
    /// Broadcasts a custom packet to all clients except the specified one.
    /// </summary>
    /// <typeparam name="T">The type of the custom packet to send.</typeparam>
    /// <param name="data">The packet data to send.</param>
    /// <param name="excludedClientInfo">The client info string to exclude from the broadcast.</param>
    [PublicApi]
    public void SendDataToAllExcept<T>(T data, IPEndPoint? excludedClientInfo) where T : ICustomPacket
    {
        if (OutgoingCustom<T>.TryCreate(data, out var packet))
            Broadcast(packet, excludedClientInfo);
    }

    internal void SendToAllExcept<T>(T packet, IPEndPoint? excludedClientInfo) where T : IPacket
        => Broadcast(new Outgoing<T>(packet), excludedClientInfo);
}