using HarmonyLib;
using SR2MP.Packets.LandPlots;

namespace SR2MP.Patches.LandPlots;

[HarmonyPatch(typeof(FillableAshSource), nameof(FillableAshSource.AddAsh))]
internal static class OnIncineratorAshAdd
{
    public static void Postfix(FillableAshSource __instance, float amount)
    {
        if (HandlingPacket) return;

        var packet = new IncineratorUpdatePacket()
        {
            IncineratorId = __instance.gameObject.GetComponentInParent<LandPlotLocation>()._id,
            Amount = amount
        };

        Main.SendToAllOrServer(packet);
    }
}

[HarmonyPatch(typeof(FillableAshSource), nameof(FillableAshSource.ConsumeAsh))]
internal static class OnIncineratorAshConsume
{
    public static void Postfix(FillableAshSource __instance)
    {
        if (HandlingPacket) return;

        var packet = new IncineratorUpdatePacket()
        {
            IncineratorId = __instance.gameObject.GetComponentInParent<LandPlotLocation>()._id,
            Amount = 0
        };

        Main.SendToAllOrServer(packet);
    }
}