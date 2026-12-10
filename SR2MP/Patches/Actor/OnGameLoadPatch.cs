using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Components.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Actor;

[HarmonyPatch(typeof(SceneContext), nameof(SceneContext.Start))]
internal static class OnGameLoadPatch
{
    public static void Postfix() => Main.Server.OnServerStarted += () =>
    {
        foreach (var actor in GameState.identifiables)
        {
            if (actor.value.TryCast<ActorModel>() == null) continue;

            // Drones dont get NetworkActor
            if (NetworkDroneManager.IsDroneModel(actor.value)) continue;

            var transform = actor.value.Transform;

            if (!transform)
                continue;
            
            var networkComponent = transform.GetComponent<NetworkActor>();

            NetworkActorManager.Owners.Record(actor.value.actorId.Value, LocalID, 0);

            if (networkComponent)
            {
                networkComponent.LocallyOwned = true;
                continue;
            }
            
            var networkComponent2 = transform.gameObject.AddComponent<NetworkActor>();
            networkComponent2.LocallyOwned = true;

            ActorManager.Actors[actor.value.actorId.Value] = actor.value;
        }

        GameState._actorIdProvider._nextActorId =
            NetworkActorManager.HighestActorIdBetween(0, ActorIdOffset) + 10;
    };
}