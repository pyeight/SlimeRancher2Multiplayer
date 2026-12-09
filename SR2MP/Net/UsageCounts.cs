using System.Security.Cryptography;
using MelonLoader.Utils;
using SR2MP.Shared.Session;

namespace SR2MP.Net;

/// <summary>
/// Anonymous player counts for worlds opened by port
/// </summary>
internal static class UsageCounts
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(60);

    private static string? world;
    private static DateTime last = DateTime.MinValue;
    private static bool sentAny;
    private static bool? enabled;

    private static string SwitchPath => Path.Combine(MelonEnvironment.UserDataDirectory, "SR2MP", "no-usage-counts");

    /// <summary>
    /// Counted unless the player turned it off
    /// </summary>
    internal static bool Enabled
    {
        get
        {
            try
            {
                return enabled ??= !File.Exists(SwitchPath);
            }
            catch
            {
                return false;
            }
        }
        set
        {
            enabled = value;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SwitchPath)!);

                if (value) File.Delete(SwitchPath);
                else File.WriteAllText(SwitchPath, "off");
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Could not remember the choice about usage counts: {ex.Message}");
            }

            if (!value) Close();
        }
    }

    internal static void Tick()
    {
        if (!Main.Server.IsRunning || !MultiplayerSession.Direct || !Enabled)
        {
            Close();
            return;
        }

        if (DateTime.UtcNow - last < Every) return;

        last = DateTime.UtcNow;
        world ??= Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        sentAny = true;

        var body = $"{{\"world\":\"{world}\",\"players\":{Math.Clamp(Main.Server.ClientManager.ClientCount + 1, 1, 64)},\"gameVersion\":\"{BuildInfo.ExactGameVersion}\"}}";

        _ = OnlineLink.Directory.PostAnonymousAsync("/stats/ping", body);
    }

    private static void Close()
    {
        if (world == null) return;

        if (sentAny)
            _ = OnlineLink.Directory.PostAnonymousAsync("/stats/ping",
                $"{{\"world\":\"{world}\",\"players\":1,\"gameVersion\":\"{BuildInfo.ExactGameVersion}\",\"closing\":true}}");

        world = null;
        sentAny = false;
        last = DateTime.MinValue;
    }
}