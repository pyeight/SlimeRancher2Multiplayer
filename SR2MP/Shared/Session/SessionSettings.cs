using SR2MP.Components.UI;
using SR2MP.Packets.Internal;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Voice;

namespace SR2MP.Shared.Session;

internal static class SessionSettings
{
    /// <summary>
    /// Whether every player keeps their own upgrades instead of sharing the host's upgrades
    /// </summary>
    internal static bool SeparateUpgrades { get; private set; }

    internal static void HostSetCheats(bool allow)
    {
        if (!Main.Server.IsRunning) return;

        Main.StoreConfigValue("allow_cheats", allow);

        Apply(allow, VoiceSettings.Proximity, SeparateUpgrades, Main.Username);

        Broadcast();
    }

    internal static void HostSetVoiceProximity(bool proximity)
    {
        if (!Main.Server.IsRunning) return;

        VoiceSettings.HostSetProximity(proximity);

        Apply(CheatsEnabled, proximity, SeparateUpgrades, Main.Username);

        Broadcast();
    }

    internal static void HostSetSeparateUpgrades(bool separate)
    {
        if (!Main.Server.IsRunning) return;

        Main.StoreConfigValue("separate_upgrades", separate);

        Apply(CheatsEnabled, VoiceSettings.Proximity, separate, Main.Username);

        Broadcast();

        if (!separate)
            Main.Server.SendToAll(ReSyncManager.CreateUpgradesPacket());
    }

    /// <summary>
    /// The host's saved choice becomes the session's settings once started
    /// </summary>
    internal static void AdoptHostPreferences()
    {
        SeparateUpgrades = Main.SeparateUpgrades;

        VoiceSettings.AdoptHostPreference();
    }

    /// <summary>
    /// What a joining client is told about the session
    /// </summary>
    internal static void AdoptFromHost(bool voiceProximity, bool separateUpgrades)
    {
        SeparateUpgrades = separateUpgrades;

        VoiceSettings.ApplyProximity(voiceProximity);
    }

    internal static void Apply(bool allowCheats, bool voiceProximity, bool separateUpgrades, string changedBy)
    {
        var cheatsChanged = CheatsEnabled != allowCheats;
        var voiceChanged = VoiceSettings.Proximity != voiceProximity;
        var upgradesChanged = SeparateUpgrades != separateUpgrades;

        CheatsEnabled = allowCheats;
        SeparateUpgrades = separateUpgrades;

        VoiceSettings.ApplyProximity(voiceProximity);

        var who = string.IsNullOrWhiteSpace(changedBy) ? "The host" : changedBy;

        if (cheatsChanged)
            Announce(allowCheats
                ? $"{who} turned cheats on for everyone"
                : $"{who} turned cheats off for everyone");

        if (voiceChanged)
            Announce(voiceProximity
                ? $"{who} set voices to proximity"
                : $"{who} set voices to global");

        if (upgradesChanged)
            Announce(separateUpgrades
                ? $"{who} made upgrades personal: everybody keeps their own from now on"
                : $"{who} made upgrades shared: everybody has the host's from now on");
    }

    private static void Broadcast() =>
        Main.Server.SendToAll(new SessionSettingsPacket
        {
            AllowCheats      = CheatsEnabled,
            VoiceProximity   = VoiceSettings.Proximity,
            SeparateUpgrades = SeparateUpgrades,
            ChangedBy        = Main.Username
        });

    private static void Announce(string message)
    {
        try
        {
            if (ChatOverlay.Instance != null)
                ChatOverlay.Instance.RegisterSystemMessage(message, Guid.NewGuid().ToString("N"),
                    ChatOverlay.SystemMessageNormal);
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Could not announce a session setting: {ex.Message}");
        }

        SrLogger.LogMessage(message);
    }
}