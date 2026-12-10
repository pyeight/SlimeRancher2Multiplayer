using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.UI.Map;
using SR2MP.Components.Player;

namespace SR2MP.Patches.Map;

[HarmonyPatch(typeof(MapUI), nameof(MapUI.Start))]
internal static class OnMapUIStart
{
    public static void Prefix(MapUI __instance)
    {
        ActiveMapUI = __instance;

        foreach (var remote in PlayerManager.GetAllPlayers())
        {
            if (remote.PlayerId == LocalID) continue;
            if (!PlayerObjects.TryGetValue(remote.PlayerId, out var body)) continue;

            body.GetComponent<NetworkPlayer>()?.CreateMapMarker(__instance);
        }
    }
}