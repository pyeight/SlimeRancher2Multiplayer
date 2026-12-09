using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;

namespace SR2MP.Patches.Slime;

/// <summary>
/// An angler slime's burst
/// </summary>
[HarmonyPatch(typeof(DazeUtil), nameof(DazeUtil.DazeSurroundings))]
internal static class OnSlimeDaze
{
    public static void Postfix(GameObject obj)
    {
        if (HandlingPacket || (!Main.Server.IsRunning && !Main.Client.IsConnected) || !obj) return;

        var actor = obj.GetComponent<NetworkActor>();

        if (!actor || !actor.LocallyOwned || !obj.GetComponent<DazePeriodically>() || actor.ActorId.Value == 0) return;

        Main.SendToAllOrServer(new SlimeBurstPacket { ActorId = actor.ActorId, What = SlimeBurstPacket.Kind.Daze });
    }
}