using HarmonyLib;
using Activator = Il2CppSystem.Activator;
using Type = Il2CppSystem.Type;

namespace SR2MP.Patches.UI;

internal static class GUIStateObjectsMultiPatch
{
    private static Dictionary<int, Il2CppSystem.Object> stateCache = new();

    [HarmonyPatch(typeof(GUIStateObjects), nameof(GUIStateObjects.QueryStateObject))]
    internal static class QueryStateObject
    {
        public static bool Prefix(Type t, int controlID, ref Il2CppSystem.Object __result)
        {
            var il2CppObject = stateCache[controlID];
            __result = (t.IsInstanceOfType(il2CppObject) ? il2CppObject : null)!;
            return false;
        }
    }

    [HarmonyPatch(typeof(GUIStateObjects), nameof(GUIStateObjects.GetStateObject))]
    internal static class GetStateObject
    {
        public static bool Prefix(Type t, int controlID, ref Il2CppSystem.Object __result)
        {
            if (!stateCache.TryGetValue(controlID, out var instance) || instance.GetIl2CppType() != t)
            {
                instance = Activator.CreateInstance(t);
                stateCache[controlID] = instance;
            }

            __result = instance;
            return false;
        }
    }
}