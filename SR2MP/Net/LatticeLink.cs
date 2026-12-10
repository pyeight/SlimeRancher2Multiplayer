using System.Buffers;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Lattice;
using Lattice.Configuration;
using Lattice.Dispatch;
using Lattice.Logging;
using SR2MP.Packets.Utils;
using SR2MP.Shared;
using SR2MP.Shared.Utils;
using LHandler = Lattice.Packets.IPacketHandler;
using LReader = Lattice.Packets.PacketReader;
using LReliability = Lattice.Packets.PacketReliability;
using PacketHandlerAttribute = SR2MP.Packets.Utils.PacketHandlerAttribute;
using PacketReader = SR2MP.Packets.Utils.PacketReader;
using LogLevel = Lattice.Logging.LogLevel;

namespace SR2MP.Net;

internal static class LatticeLink
{
    private static bool deliveriesRegistered;
    private static readonly HashSet<string> heard = new();

    private static readonly InboundBudget VoiceAllowance = new(packetsPerSecond: 60, packetBurst: 120, bytesPerSecond: 40_000, byteBurst: 80_000);

    internal const ushort VoiceId = 200;

    private static NetworkConfiguration Base() => new()
    {
        TypeWidth = PacketTypeWidth.Byte,
        ProtocolVersion = 2,
        Identity = new SessionIdentity
        {
            Game = "Slime Rancher 2",
            GameVersion = BuildInfo.ExactGameVersion,
            Mod = BuildInfo.ID,
            ModVersion = BuildInfo.Version
        },
        AllowLoopback = DevMode,
        Dispatcher = ImmediateDispatcher.Instance,
        Logger = new ModLogger(),
        MaxConnections = 16,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        ConnectionTimeout = TimeSpan.FromSeconds(10),
        HeartbeatInterval = TimeSpan.FromSeconds(2)
    };

    /// <summary>
    /// How the session is configured
    /// </summary>
    internal static NetworkConfiguration Configuration(string password = "")
    {
        var configuration = Base();

        if (password.Length == 0) return configuration;

        configuration.Encryption = EncryptionMode.Authenticated;
        configuration.SharedSecret = password;

        return configuration;
    }

    /// <summary>
    /// Tells Lattice how each packet type travels
    /// </summary>
    /// <remarks>
    /// A type sent through a <see cref="PickedPerPacketAttribute"/> packet stays out,
    /// and carries its delivery in the header instead
    /// </remarks>
    internal static void RegisterDeliveries()
    {
        if (deliveriesRegistered) return;

        deliveriesRegistered = true;

        var deliveries = new Dictionary<PacketType, (PacketReliability, NetworkChannel)>();
        var varying = new HashSet<PacketType> { PacketType.None };

        foreach (var type in AccessTools.GetTypesFromAssembly(Main.Core))
        {
            if (type.IsAbstract || type.IsInterface || !typeof(IPacket).IsAssignableFrom(type)) continue;

            if (type.IsDefined(typeof(PickedPerPacketAttribute), false)) continue;

            if (CreateDefinition(type) is not { } packet) continue;

            var delivery = (packet.Reliability, packet.Channel);

            if (deliveries.TryGetValue(packet.Type, out var known) && known != delivery)
                varying.Add(packet.Type);
            else
                deliveries[packet.Type] = delivery;
        }

        foreach (var (type, (reliability, channel)) in deliveries)
        {
            if (varying.Contains(type)) continue;

            Lattice.Packets.PacketRegistry.Register((byte)type, (LReliability)(byte)reliability, (byte)channel);
        }

        if (deliveries.ContainsKey((PacketType)VoiceId))
            SrLogger.LogError($"Packet type {VoiceId} is the voice id, it cannot be shared with a packet");
    }

    private static IPacket? CreateDefinition(Type type)
    {
        try
        {
            return Activator.CreateInstance(type) as IPacket ?? RuntimeHelpers.GetUninitializedObject(type) as IPacket;
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Couldn't read the packet definition {type.Name}: {ex.Message}");
            return null;
        }
    }

    private static void AttachVoice(NetBase peer)
    {
        peer.RegisterHandler<VoicePacket>(VoiceId, (packet, context) =>
        {
            var hosting = context.Server != null;

            if (hosting)
            {
                if (context.Sender?.EndPoint is not { } endPoint || !Main.Server.ClientManager.TryGetClient(endPoint, out var client) || client == null)
                    return false;

                packet.SenderId = client.PlayerId;

                if (!VoiceAllowance.Allow(endPoint, packet.Audio.Length + 32)) return false;
            }

            if (packet.Audio.Length > 0)
            {
                if (heard.Add(packet.SenderId))
                    SrLogger.LogPacketSize($"Voice: first frame from {packet.SenderId} ({packet.Audio.Length} bytes)");

                var frame = new Shared.Voice.VoiceFrame(packet.Audio, packet.Sequence);
                var sender = packet.SenderId;

                MainThreadDispatcher.Instance?.Enqueue(() => Shared.Managers.VoiceManager.Deliver(sender, frame));
            }

            return hosting;
        });
    }

    /// <summary>
    /// Points every packet type at their handler
    /// </summary>
    internal static void Attach(NetBase peer, HandlerTable table)
    {
        RegisterDeliveries();
        AttachVoice(peer);

        table.Attach(peer);
    }

    private sealed class ModLogger : ILatticeLogger
    {
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Debug;

        public void Log(LogLevel level, string message)
        {
            switch (level)
            {
                case LogLevel.Error:
                    SrLogger.LogError(message);
                    break;

                case LogLevel.Warning:
                    SrLogger.LogWarning(message);
                    break;

                case LogLevel.Info:
                    SrLogger.LogMessage(message);
                    break;

                default:
                    SrLogger.LogDebug(message);
                    break;
            }
        }
    }
}

/// <summary>
/// The mod's packet handlers
/// </summary>
internal sealed class HandlerTable
{
    private static readonly InboundBudget Allowance = new(packetsPerSecond: 1500, packetBurst: 3000, bytesPerSecond: 1_500_000, byteBurst: 3_000_000);

    private readonly Dictionary<byte, IPacketHandler> handlers = new();
    private readonly bool serverSide;

    internal HandlerTable(bool serverSide, Assembly assembly)
    {
        this.serverSide = serverSide;

        foreach (var type in AccessTools.GetTypesFromAssembly(assembly))
        {
            if (type.IsAbstract) continue;

            var attribute = type.GetCustomAttribute<PacketHandlerAttribute>();

            if (attribute == null) continue;

            if (serverSide && attribute.HandlerType == HandlerType.Client) continue;
            if (!serverSide && attribute.HandlerType == HandlerType.Server) continue;

            try
            {
                if (Activator.CreateInstance(type) is not IPacketHandler handler) continue;

                switch (handler)
                {
                    case IServerPacketHandler server when serverSide:
                        server.IsServerSide = true;
                        break;

                    case IClientPacketHandler client when !serverSide:
                        client.IsServerSide = false;
                        break;

                    default:
                        continue;
                }

                handlers[attribute.PacketType] = handler;
            }
            catch (Exception ex)
            {
                SrLogger.LogError($"Failed to register handler {type.Name}: {ex}");
            }
        }

        SrLogger.LogMessage($"Registered {handlers.Count} {(serverSide ? "server" : "client")} packet handlers");
    }

    internal void Attach(NetBase peer)
    {
        foreach (var (type, handler) in handlers)
            peer.RegisterHandler(type, new Inbound(handler, serverSide));
    }

    /// <summary>
    /// Hands a received packet to its handler
    /// </summary>
    private sealed class Inbound : LHandler
    {
        private readonly IPacketHandler handler;
        private readonly bool serverSide;

        internal Inbound(IPacketHandler handler, bool serverSide)
        {
            this.handler = handler;
            this.serverSide = serverSide;
        }

        public void Invoke(LReader reader, Lattice.PacketContext context)
        {
            var sender = context.Sender?.EndPoint;
            var length = reader.BytesRemaining;

            if (serverSide && (sender == null || !Allowance.Allow(sender, length))) return;

            var dispatcher = MainThreadDispatcher.Instance;

            if (dispatcher is null) return;

            var body = ArrayPool<byte>.Shared.Rent(Math.Max(length, 1));
            reader.ReadToSpan(body.AsSpan(0, length));

            var view = PacketReader.Borrow(body, length, rented: true);

            if (serverSide)
                dispatcher.Enqueue(new ServerHandleCache(view, (IServerPacketHandler)handler, sender!));
            else
                dispatcher.Enqueue(new ClientHandleCache(view, (IClientPacketHandler)handler));
        }
    }
}