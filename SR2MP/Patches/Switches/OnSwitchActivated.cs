using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.World;
using SR2MP.Packets.Switch;

namespace SR2MP.Patches.Switches;

internal static class OnSwitchActivated
{
    [HarmonyPatch(typeof(WorldStatePrimarySwitch), nameof(WorldStatePrimarySwitch.SetStateForAll))]
    internal static class Primary
    {
        public static void Postfix(WorldStatePrimarySwitch __instance, SwitchHandler.State state, bool immediate)
            => Announce(__instance.SwitchDefinition.ID, state, immediate);
    }

    [HarmonyPatch(typeof(WorldStateSecondarySwitch), nameof(WorldStateSecondarySwitch.SetState))]
    internal static class Secondary
    {
        public static void Postfix(WorldStateSecondarySwitch __instance, SwitchHandler.State state, bool immediate)
            => Announce(__instance._primary.SwitchDefinition.ID, state, immediate);
    }

    [HarmonyPatch(typeof(WorldStateInvisibleSwitch), nameof(WorldStateInvisibleSwitch.SetStateForAll))]
    internal static class Invisible
    {
        public static void Postfix(WorldStateInvisibleSwitch __instance, SwitchHandler.State state, bool immediate)
            => Announce(__instance.SwitchDefinition.ID, state, immediate);
    }

    private static void SendPacket(SwitchHandler.State state, string id, bool immediate)
    {
        if (HandlingPacket) return;

        Main.SendToAllOrServer(new WorldSwitchPacket
        {
            ID = id,
            State = state,
            Immediate = immediate
        });
    }
}