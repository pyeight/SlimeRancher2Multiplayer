using System.Text;
using JetBrains.Annotations;
using Lattice.Joining;
using SR2MP.Api;
using SR2MP.Client.Models;
using SR2MP.Components.UI;
using SR2MP.Net;
using SR2MP.Packets.Internal;
using SR2MP.Packets.Player;
using SR2MP.Packets.Utils;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;
using LClient = Lattice.Client.NetClient;

namespace SR2MP.Client;

/// <summary>
/// Provides the main client interface.
/// </summary>
public sealed class SR2MPClient
{
    private LClient? net;
    private HandlerTable? table;

    private volatile bool isConnected;
    private volatile bool isConnecting;
    private volatile bool serverAnswered;
    private const int AnswerWaitSeconds = 10;
    private Timer? answerWatchdog;

    private bool shownConnectionError;
    private bool subscribedToQuitting;

    /// <summary>
    /// Gets a value indicating the connection status of the client.
    /// </summary>
    public bool IsConnected => isConnected;
    
    /// <summary>
    /// Gets a value indicating the connection status of the client.
    /// </summary>
    public bool IsConnecting => isConnecting;

    /// <summary>
    /// Gets a value indicating whether the client is currently fully in a world
    /// </summary>
    internal bool IsJoined => isConnected && serverAnswered;

    /// <summary>
    /// Gets a value indicating the client's identifier.
    /// </summary>
    public string PlayerId { get; private set; } = string.Empty;

    /// <summary>
    /// Occurs when the client successfully connects to the server.
    /// </summary>
    /// <remarks>The parameter typically provides the connection details or the assigned client ID.</remarks>
    public event Action<string>? OnConnected;

    /// <summary>
    /// Occurs when the client is disconnected from the server.
    /// </summary>
    public event Action? OnDisconnected;

    /// <summary>
    /// Occurs when a new remote player joins the multiplayer session.
    /// </summary>
    /// <remarks>The parameter provides the unique identifier of the player who joined.</remarks>
    public event Action<string>? OnPlayerJoined;

    /// <summary>
    /// Occurs when a remote player leaves the multiplayer session.
    /// </summary>
    /// <remarks>The parameter provides the unique identifier of the player who left.</remarks>
    public event Action<string>? OnPlayerLeft;

    /// <summary>
    /// Occurs when a remote player's state (such as position, rotation, or animation) is updated.
    /// </summary>
    /// <remarks>The first parameter is the player's unique ID, and the second is their updated <see cref="RemotePlayer"/> data.</remarks>
    public event Action<string, RemotePlayer>? OnPlayerUpdate;

    internal SR2MPClient()
    {
        PlayerManager.OnPlayerAdded += playerId => OnPlayerJoined?.Invoke(playerId);
        PlayerManager.OnPlayerRemoved += playerId => OnPlayerLeft?.Invoke(playerId);
        PlayerManager.OnPlayerUpdated += (playerId, player) => OnPlayerUpdate?.Invoke(playerId, player);
    }

    private bool CanStart()
    {
        if (Main.Server.IsRunning)
        {
            SrLogger.LogWarning("You can not join a world while hosting a server.");
            return false;
        }

        if (isConnected)
        {
            SrLogger.LogWarning("You are already connected to a Server!");
            return false;
        }

        if (isConnecting)
        {
            SrLogger.LogWarning("You are already trying to connect to a Server!");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Joins a world at an address
    /// </summary>
    internal void Connect(string serverIp, int port, string password = "")
    {
        if (!CanStart()) return;

        if (serverIp == "127.0.0.1" && !DevMode)
        {
            SrLogger.LogWarning("You can not connect to this IP!");
            SrLogger.LogWarning("If you want to connect to someone on your local network, use their local IP!");
            SrLogger.LogWarning("To get the local IP, check your routers Website or use the 'ìpconfig' command prompt command!");
            return;
        }
        
        isConnecting = true;

        try
        {
            var client = new LClient(LatticeLink.Configuration(password));

            Prepare(client);

            client.Connect(serverIp, port, Main.RawUsername, Encoding.UTF8.GetBytes("i:" + PlayerIds.LocalInstall));

            StartConnectionTimer();

            SrLogger.LogMessage("Connecting to the Server...", $"Connecting to {serverIp}:{port}...");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error connecting to the Server: {ex}");
            serverAnswered = false;
            isConnected = false;
            isConnecting = false;
            throw;
        }
    }

    /// <summary>
    /// Joins a world by its join code, falls back to the relay
    /// </summary>
    /// <returns> Why it failed, or null if it worked </returns>
    internal async Task<string?> JoinWithCodeAsync(string code, string password = "")
    {
        if (!CanStart()) return "You are already in a session";

        isConnecting = true;

        try
        {
            var found = await OnlineLink.Directory.Resolve(code);

            if (found == null)
            {
                isConnecting = false;

                if (OnlineLink.Directory.LastErrorWasNotFound) return ServerGone;

                return OnlineLink.Directory.LastError.Length > 0
                    ? OnlineLink.Directory.LastError
                    : "Nobody answered at that join code";
            }

            return await JoinResolvedAsync(found, password, "Nobody answered at that join code");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error joining by code: {ex}");

            isConnecting = false;

            return "Could not join: " + ex.Message;
        }
    }

    /// <summary>
    /// What a join answers with when the service has no such world
    /// </summary>
    private const string ServerGone = "Could not connect: server doesn't exist (just went offline?)";

    /// <summary>
    /// What a join answers with when the world asks for a password and none was given
    /// </summary>
    internal const string PasswordRequired = "This world has a password";

    private async Task<string?> JoinResolvedAsync(RelayLookup found, string password, string silence)
    {
        if (found.Passworded && password.Length == 0)
        {
            isConnecting = false;

            return PasswordRequired;
        }

        refusal = null;
        endedWith = null;
        endedMessage = string.Empty;

        var options = new SessionOptions
        {
            Configuration = LatticeLink.Configuration(found.Passworded ? password : string.Empty),
            Directory = OnlineLink.Directory,
            ConfigureClient = Prepare
        };

        StartConnectionTimer();

        var client = await Session.JoinResolved(found, Main.RawUsername, options);

        if (client != null) return null;

        isConnecting = false;
        StopConnectionTimer();

        return FailureText();
    }

    /// <summary>
    /// Joins a world picked from the server list
    /// </summary>
    /// <returns> Why it failed, or null if it worked </returns>
    internal async Task<string?> JoinListedAsync(string sessionId, string password = "")
    {
        if (!CanStart()) return "You are already in a session";

        isConnecting = true;

        try
        {
            var found = await OnlineLink.Directory.ResolveSession(sessionId);

            if (found == null)
            {
                isConnecting = false;

                if (OnlineLink.Directory.LastErrorWasNotFound) return ServerGone;

                return OnlineLink.Directory.LastError.Length > 0
                    ? OnlineLink.Directory.LastError
                    : "That world does not exist any more";
            }

            return await JoinResolvedAsync(found, password, "Nobody answered at that world");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error joining a listed world: {ex}");

            isConnecting = false;

            return "Could not join: " + ex.Message;
        }
    }

    private void Prepare(LClient client)
    {
        table ??= new HandlerTable(false, Main.Core);

        LatticeLink.Attach(client, table);

        client.OnConnect += (_, payload) => OnTransportConnected(client, payload);
        client.OnDisconnect += (reason, message) => OnTransportDisconnected(client, reason, message);

        if (!subscribedToQuitting)
        {
            subscribedToQuitting = true;
            MainThreadDispatcher.Instance.Enqueue(() => Application.quitting += new Action(Disconnect));
        }
    }

    private void StopConnectionTimer()
    {
        answerWatchdog?.Dispose();
        answerWatchdog = null;
    }

    private void StartConnectionTimer()
    {
        serverAnswered = false;
        answerWatchdog?.Dispose();
        answerWatchdog = new Timer(OnAnswerOverdue, null,
            TimeSpan.FromSeconds(AnswerWaitSeconds * 2), Timeout.InfiniteTimeSpan);
    }

    private void OnTransportConnected(LClient client, byte[] payload)
    {
        net = client;
        isConnected = true;

        PlayerId = Encoding.UTF8.GetString(payload);

        SrLogger.LogMessage("Connected. Joining the world...", $"Connected as {PlayerId}");

        SendPacket(new ConnectPacket { Username = Main.Username });
    }

    private string? refusal;
    private Lattice.DisconnectReason? endedWith;
    private string endedMessage = string.Empty;

    /// <summary>
    /// Why a join didn't open
    /// </summary>
    private string FailureText()
    {
        if (refusal != null && refusal.StartsWith("Too many password attempts", StringComparison.Ordinal))
            return "Could not connect: too many password attempts";

        if (endedWith == Lattice.DisconnectReason.ConnectFailed && endedMessage.Contains("key exchange", StringComparison.OrdinalIgnoreCase))
            return "Could not connect: wrong password";

        return "Could not connect: no connection";
    }

    private void OnTransportDisconnected(LClient client, Lattice.DisconnectReason reason, string message)
    {
        if (reason == Lattice.DisconnectReason.Denied) refusal = message;

        endedWith = reason;
        endedMessage = message;

        if (!ReferenceEquals(client, net) && net != null) return;

        if (reason == Lattice.DisconnectReason.ClientLeft) return;

        SrLogger.LogMessage($"The connection ended: {reason} {message}".Trim());

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            if (!isConnected && !isConnecting) return;

            isConnected = true;
            Disconnect();
        });
    }

    private void OnAnswerOverdue(object? state)
    {
        if (serverAnswered || (!isConnected && !isConnecting))
            return;

        SrLogger.LogError("Connection timeout: Server did not respond");

        isConnecting = false;

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            isConnected = true;
            Disconnect();
        });
    }

    internal void UpdateConnectionStatus(bool state) => isConnected = state;

    internal void SendNative(Lattice.Packets.IPacket packet)
    {
        if (isConnected) net?.Send(packet);
    }

    internal void SendPacket<T>(T packet) where T : IPacket => Transmit(new Outgoing<T>(packet));

    /// <summary>
    /// Sends a packet over the network.
    /// </summary>
    /// <typeparam name="T">The type of the packet to send.</typeparam>
    /// <param name="data">The packet data to send.</param>
    [PublicApi]
    public void SendData<T>(T data) where T : ICustomPacket
    {
        if (OutgoingCustom<T>.TryCreate(data, out var packet))
            Transmit(packet);
    }

    private void Transmit<TPacket>(TPacket packet) where TPacket : Lattice.Packets.IPacket
    {
        var client = net;

        if (client == null || !isConnected)
        {
            SrLogger.LogWarning("Cannot send packet: Not connected to a Server!");
            return;
        }

        try
        {
            client.Send(packet);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to send packet: {ex}");
        }
    }

    internal void Disconnect()
    {
        if (!isConnected)
            return;

        try
        {
            ChatOverlay.Instance.ClearChatMessages();

            if (!shownConnectionError)
            {
                ChatOverlay.Instance.RegisterSystemMessage(
                    "You disconnected from the world!",
                    $"SYSTEM_DISCONNECT_LOCAL_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    ChatOverlay.SystemMessageDisconnect);
            }
            try
            {
                PlayerStateManager.SyncLocal();
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Could not send the final player state: {ex.Message}");
            }

            try
            {
                var leavePacket = new PlayerLeavePacket
                {
                    Type = PacketType.PlayerLeave,
                    PlayerId = PlayerId
                };

                SendPacket(leavePacket);
                net?.Flush();
            }
            catch (Exception failure)
            {
                SrLogger.LogWarning($"The leave packet could not be sent: {failure.Message}");
            }

            serverAnswered = false;
            isConnecting = false;
            isConnected = false;

            StopConnectionTimer();

            var client = net;

            net = null;

            try
            {
                client?.Disconnect("Left the world");
                client?.Dispose();
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Could not close the connection cleanly: {ex.Message}");
            }

            foreach (var player in GetAllRemotePlayers())
            {
                var playerId = player.PlayerId;

                if (!PlayerObjects.TryGetValue(playerId, out var playerObject))
                    continue;

                if (playerObject)
                {
                    Object.Destroy(playerObject);
                    SrLogger.LogPacketSize($"Destroyed player object for {playerId}");
                }

                PlayerObjects.Remove(playerId);
            }

            PlayerManager.Clear();
            PlayerIndex.Clear();
            ApiHandlers.ClearNetIds();
            NetworkActorManager.Owners.Clear();
            NetworkDroneManager.Owners.Clear();

            SrLogger.LogMessage("Disconnected from server");
            InvokeDisconnected();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Error during disconnect: {ex}");
        }
    }

    internal void NotifyConnected()
    {
        isConnecting = false;
        isConnected = true;
        serverAnswered = true;

        StopConnectionTimer();

        InvokeConnected();
    }
    
    private void InvokeConnected()
    {
        var subscribers = OnConnected;

        if (subscribers == null)
            return;

        foreach (var subscriber in subscribers.GetInvocationList())
        {
            try
            {
                ((Action<string>)subscriber).Invoke(PlayerId);
            }
            catch (Exception ex)
            {
                var method = subscriber.Method;
                SrLogger.LogError($"OnConnected subscriber {method.DeclaringType?.FullName}.{method.Name} failed: {ex}");
            }
        }
    }
    
    private void InvokeDisconnected()
    {
        var subscribers = OnDisconnected;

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
                SrLogger.LogError($"OnDisconnected subscriber {method.DeclaringType?.FullName}.{method.Name} failed: {ex}");
            }
        }
    }

    /// <summary>
    /// Retrieves a specific remote player by their unique identifier.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player to retrieve.</param>
    /// <returns>The <see cref="RemotePlayer"/> instance if found; otherwise, <c>null</c>.</returns>
    public static RemotePlayer? GetRemotePlayer(string playerId) => PlayerManager.GetPlayer(playerId);

    /// <summary>
    /// Retrieves a list of all currently connected remote players.
    /// </summary>
    /// <returns>A <see cref="List{RemotePlayer}"/> containing all active remote players in the session.</returns>
    private static List<RemotePlayer> GetAllRemotePlayers() => PlayerManager.GetAllPlayers();
}