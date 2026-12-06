using Starlight.Saving;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Used to back up saves for specified reasons
/// </summary>
internal static class SaveBackupManager
{
    internal const string BeforeHost = "sr2mp.before_host";
    internal const string BeforeConnect = "sr2mp.before_connect";
    internal const string AfterDisconnect = "sr2mp.after_disconnect";
    internal const string Manual = "sr2mp.manual";
    internal const string WhileOffline = "sr2mp.offline";
    internal const string WhileHost = "sr2mp.hosting";
    internal const string WhileConnected = "sr2mp.connected";

    internal static string BackupRoot => StarlightSaveBackups.BackupRoot;

    /// <summary>
    /// Registers all the save backup reasons
    /// </summary>
    internal static void Register()
    {
        var keep = Main.SaveBackupPruning ? Main.SaveBackupCount : int.MaxValue;

        StarlightSaveBackups.Register(new BackupReason(BeforeHost, BuildInfo.ID, keep, Forced: true));
        StarlightSaveBackups.Register(new BackupReason(BeforeConnect, BuildInfo.ID, keep, Forced: true));
        StarlightSaveBackups.Register(new BackupReason(AfterDisconnect, BuildInfo.ID, keep));
        StarlightSaveBackups.Register(new BackupReason(Manual, BuildInfo.ID, keep, Forced: true));

        StarlightSaveBackups.Register(new BackupReason(WhileOffline, BuildInfo.ID, keep, Periodic: true));
        StarlightSaveBackups.Register(new BackupReason(WhileHost, BuildInfo.ID, keep, Periodic: true));
        StarlightSaveBackups.Register(new BackupReason(WhileConnected, BuildInfo.ID, keep, Periodic: true));
    }

    /// <summary>
    /// Called as the game writes a save
    /// </summary>
    internal static void BackupOnce(string fileName)
    {
        if (!Main.SaveBackups) return;

        Register();
        StarlightSaveBackups.Request(CurrentReason(), fileName);
    }

    internal static void BackupBeforeHost() => RequestForced(BeforeHost);

    internal static void BackupBeforeConnect() => RequestForced(BeforeConnect);

    internal static void BackupAfterDisconnect() => RequestForced(AfterDisconnect);

    internal static bool BackupNow() => Request(Manual);

    private static string CurrentReason()
        => Main.Server.IsRunning ? WhileHost
            : Main.Client.IsJoined ? WhileConnected
            : WhileOffline;

    private static void RequestForced(string reason)
    {
        if (Main.SaveBackupDisableForced) return;

        Request(reason);
    }

    private static bool Request(string reason)
    {
        Register();

        return StarlightSaveBackups.Request(reason);
    }
}