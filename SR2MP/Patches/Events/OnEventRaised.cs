using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Event;
using SR2MP.Packets.World;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Events;

[HarmonyPatch(typeof(EventDirector), nameof(EventDirector.RaiseEvent))]
internal static class OnEventRaised
{
    // Todo: Causes lags under **VERY SPECIFIC CIRCUMSTANCES**
    public static void Postfix(IGameEvent gameEvent, int count)
    {
        if (gameEvent == null) return;

        // This is intentionally left behind
        // SrLogger.LogDebug($"GameEvent raised: EventKey='{gameEvent.EventKey}' DataKey='{gameEvent.DataKey}' Count={count}");

        if (HandlingPacket) return;
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        var eventKey = gameEvent.EventKey;
        if (string.IsNullOrEmpty(eventKey)) return;

        // Zones have no string producer, so they cannot go the general way
        if (eventKey == ZoneUnlockedKey)
        {
            Main.SendToAllOrServer(new MapUnlockPacket { NodeID = gameEvent.DataKey, IsZone = true });
            return;
        }

        if (!NetworkEventManager.HasProducer(eventKey))
            return;

        if (!NetworkEventManager.ShouldSync(eventKey, gameEvent.DataKey)) return;

        NetworkEventManager.SendEventRaised(eventKey, gameEvent.DataKey);
    }
}