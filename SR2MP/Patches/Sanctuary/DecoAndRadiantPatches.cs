using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Sanctuary;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Packets.Sanctuary;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Sanctuary;

[HarmonyPatch(typeof(DecoSpawner), nameof(DecoSpawner.SpawnNewDeco))]
internal static class OnDecoSpawn
{
    public static bool Prefix(DecoSpawner __instance) => NetworkSanctuaryManager.IsSpawnOwner(__instance._sanctuaryScenegroup);

    public static void Postfix(bool __runOriginal)
    {
        if (!__runOriginal) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        var state = NetworkSanctuaryManager.CaptureDeco();

        if (state != null) Main.SendToAllOrServer(state);
    }
}

[HarmonyPatch(typeof(DecoSpawner), nameof(DecoSpawner.OnDecoPickedUp))]
internal static class OnDecoPickedUp
{
    public static void Postfix()
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        var state = NetworkSanctuaryManager.CaptureDeco();

        if (state != null) Main.SendToAllOrServer(state);
    }
}

[HarmonyPatch(typeof(RadiantSlimeDirector), nameof(RadiantSlimeDirector.MarkRadiantAsLost))]
internal static class OnRadiantLost
{
    public static void Postfix(IdentifiableType id, double lostTime, bool isLargo, int count)
    {
        if (!Main.SyncRadiants) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket || id == null) return;

        Main.SendToAllOrServer(new RadiantLostPacket
        {
            TypeId   = NetworkActorManager.GetPersistentID(id),
            LostTime = lostTime,
            IsLargo  = isLargo,
            Count    = count
        });
    }
}

[HarmonyPatch(typeof(RadiantSlimeDirector), nameof(RadiantSlimeDirector.DequeueEarliestLostRadiant))]
internal static class OnRadiantReturned
{
    public static void Postfix(bool __result, IdentifiableType id)
    {
        if (!Main.SyncRadiants) return;
        if (!__result || id == null) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket) return;

        Main.SendToAllOrServer(new RadiantReturnedPacket
        {
            TypeId       = NetworkActorManager.GetPersistentID(id),
            ReturnedTime = TimeDirectorNow()
        });
    }

    private static double TimeDirectorNow() => SceneContext.Instance.TimeDirector.WorldTime();
}

[HarmonyPatch(typeof(RadiantSlimeDirector), nameof(RadiantSlimeDirector.DrawFromRadiantShuffleBag))]
internal static class OnRadiantRoll
{
    public static void Postfix(RadiantSlimeDirector __instance, IdentifiableType id)
    {
        if (!Main.SyncRadiants) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket || id == null) return;

        var bags = __instance.RadiantSlimesModel?.RadiantShuffleBags;

        if (bags == null || !bags.TryGetValue(id, out var bag) || bag == null) return;

        Main.SendToAllOrServer(new RadiantBagPacket
        {
            TypeId       = NetworkActorManager.GetPersistentID(id),
            CurrentIndex = bag.CurrentIndex,
            RadiantIndex = bag.RadiantSpawnIndex,
            Size         = bag.Size
        });
    }
}

[HarmonyPatch(typeof(RadiantSlimeDirector), nameof(RadiantSlimeDirector.RegisterNewRadiantAsCollected))]
internal static class OnRadiantCollected
{
    public static void Postfix(IdentifiableType id, double collectedTime)
    {
        if (!Main.SyncRadiants) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (HandlingPacket || id == null) return;

        Main.SendToAllOrServer(new RadiantCollectedPacket
        {
            TypeId = NetworkActorManager.GetPersistentID(id),
            Time   = collectedTime
        });
    }
}