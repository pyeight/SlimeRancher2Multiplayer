using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.World;
using SR2MP.Packets.World;

namespace SR2MP.Patches.Weather;

[HarmonyPatch(typeof(LightningStrike), nameof(LightningStrike.Start))]
internal static class OnLightningActivate
{
    public static void Postfix(LightningStrike __instance)
    {
        if (__instance.gameObject.name.Contains("(net)"))
            return;

        var packet = new LightningStrikePacket { Position = __instance.transform.position };
        Main.SendToAllOrServer(packet);
    }
}

[HarmonyPatch(typeof(LightningStrike), nameof(LightningStrike.Awake))]
internal static class OnLightningAwake
{
    public static void Postfix(LightningStrike __instance)
    {
        if (Main.Client.IsConnected && !Main.Server.IsRunning)
        {
            __instance.SpawnOptions?.Clear();
        }
    }
}