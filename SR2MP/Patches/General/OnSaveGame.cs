using HarmonyLib;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;

namespace SR2MP.Patches.General;

[HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.StoreGameData))]
internal static class OnSaveGame
{
    public static void Prefix(FileStorageProvider __instance, string name)
        => SaveBackupManager.BackupOnce(name);
}

[HarmonyPatch(typeof(SceneContext), nameof(SceneContext.Start))]
internal static class OnSaveBackupSubscribe
{
    private static bool subscribed;

    public static void Postfix()
    {
        if (subscribed) return;
        subscribed = true;

        Main.Server.OnServerStarted += SaveBackupManager.BackupBeforeHost;
        Main.Client.OnConnected += _ => SaveBackupManager.BackupBeforeConnect();
        Main.Client.OnDisconnected += () =>
        {
            if (MainThreadDispatcher.Instance)
                MainThreadDispatcher.Instance.Enqueue(SaveBackupManager.BackupAfterDisconnect);
        };
    }
}