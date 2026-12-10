using JetBrains.Annotations;
using SR2MP.Packets.Internal;

namespace SR2MP.Api;

/// <summary>
/// A message sent by a mod through the API
/// </summary>
[PublicApi]
public static class ModMessage
{
    /// <summary>
    /// The largest message that will be sent, in bytes
    /// </summary>
    public const int Largest = 60 * 1024;

    /// <summary>
    /// Raised when another player's copy of a mod sends a message, on the main thread
    /// </summary>
    /// <remarks> The arguments are the kind, the sender's id and the bytes </remarks>
    public static event Action<string, string, byte[]>? Received;

    /// <summary>
    /// Whether a session is open, hosted or joined
    /// </summary>
    public static bool Available => Main.Server.IsRunning || Main.Client.IsConnected;

    /// <summary>
    /// Whether this machine hosts the session
    /// </summary>
    public static bool IsHost => Main.Server.IsRunning;

    /// <summary>
    /// The local player's id
    /// </summary>
    public static string LocalPlayer => LocalID;

    /// <summary>
    /// Sends a message to the other players
    /// </summary>
    /// <param name="kind"> Whose message this is, any stable string like "astrorancher.vessels" </param>
    /// <param name="data"> The message itself </param>
    /// <param name="hostOnly"> True to only reach the host </param>
    /// <returns> False when there was nobody to send to, or the message was empty or too large </returns>
    public static bool Send(string kind, byte[] data, bool hostOnly)
    {
        if (string.IsNullOrWhiteSpace(kind) || data == null || data.Length == 0)
            return false;

        if (data.Length > Largest)
        {
            SrLogger.LogWarning($"A '{kind}' message was not sent: {data.Length} bytes is past the {Largest} byte limit.");
            return false;
        }

        if (!Available)
            return false;

        if (hostOnly && IsHost)
            return false;

        Main.SendToAllOrServer(new ModMessagePacket
        {
            Kind     = kind,
            SenderId = LocalID,
            HostOnly = hostOnly,
            Data     = data
        });

        return true;
    }

    /// <summary>
    /// Hands an arrival to whoever is listening
    /// </summary>
    internal static void Deliver(string kind, string senderId, byte[] data)
    {
        if (Received == null) return;

        foreach (var listener in Received.GetInvocationList())
        {
            try
            {
                ((Action<string, string, byte[]>)listener)(kind, senderId, data);
            }
            catch (Exception ex)
            {
                SrLogger.LogError($"A listener for '{kind}' messages threw: {ex}");
            }
        }
    }
}