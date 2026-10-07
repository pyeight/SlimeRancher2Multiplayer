using HarmonyLib;
using SR2MP.Packets.GordoSlime;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.GordoSlime;

[HarmonyPatch(typeof(GordoEat._ReachedTarget_d__46), nameof(GordoEat._ReachedTarget_d__46.MoveNext))]
internal static class OnGordoSlimeBurstStart
{
    public static void Prefix(GordoEat._ReachedTarget_d__46 __instance)
    {
        if (__instance.__1__state != 0) return;
        if (HandlingPacket) return;

        var gordoSlime = __instance.__4__this;
        if (!gordoSlime) return;

        if (NetworkGordoSlimeManager.WasPopped(gordoSlime.Id)) return;

        NetworkGordoSlimeManager.MarkPopped(gordoSlime.Id);

        Main.SendToAllOrServer(new GordoSlimeBurstPacket
        {
            ID = gordoSlime.Id
        });
    }
}