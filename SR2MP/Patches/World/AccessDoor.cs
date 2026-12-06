using HarmonyLib;
using Il2CppMonomiPark.World;
using SR2MP.Packets.World;

namespace SR2MP.Patches.World;

[HarmonyPatch(declaringType: typeof(AccessDoor), methodName: nameof(AccessDoor.CurrState), methodType: MethodType.Setter)]
internal static class OnAccessDoorUnlock
{
    public static void Postfix(AccessDoor.State value, AccessDoor __instance)
    {
        if (HandlingPacket) return;
        
        var packet = new AccessDoorPacket
        {
            ID = __instance._id,
            State = value,
        };
        Main.SendToAllOrServer(packet);
    }
}