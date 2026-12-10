using System.Collections;
using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Player;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;
using Il2CppMonomiPark.SlimeRancher.VFX;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Actor;

using Look = SlimeAppearance.AppearanceSaveSet;

[HarmonyPatch(typeof(InstantiationHelpers), nameof(InstantiationHelpers.InstantiateActor))]
internal static class OnActorSpawn
{
    private static IEnumerator AnnounceSpawn(GameObject actor, int actorType, byte sceneGroupId,
        SlimeAppearance.AppearanceSaveSet wantedFirst, SlimeAppearance.AppearanceSaveSet wantedSecond)
    {
        yield return null;

        if (!actor)
            yield break;

        var id = actor.GetComponent<IdentifiableActor>().GetActorId();

        var pose = actor.transform;

        var packet = new ActorSpawnPacket
        {
            ActorType = actorType,
            SceneGroup = sceneGroupId,
            ActorId = id,
            Rotation = pose.rotation,
            Position = pose.position,
            SpawnType = (byte)ActorSpawnType.Actor,
            MaterialIndex = (byte)SprinkleMaterialType.none,
            OwnerId = LocalID
        };

        var slimeModel = actor.GetComponent<IdentifiableActor>()._model.TryCast<SlimeModel>();
        if (slimeModel != null)
        {
            packet.SpawnType = (byte)ActorSpawnType.Slime;
            packet.Emotions = slimeModel.Emotions;
            packet.Sleeping = slimeModel.isSleeping;
            
            var firstSet = wantedFirst != SlimeAppearance.AppearanceSaveSet.NONE
                ? wantedFirst
                : slimeModel.firstAppearanceSaveSet;
            var secondSet = wantedSecond != SlimeAppearance.AppearanceSaveSet.NONE
                ? wantedSecond
                : slimeModel.secondAppearanceSaveSet;

            var radiancy = ActorAppearanceType.Default;
            var slimeAppearanceApplicator = actor.GetComponent<SlimeAppearanceApplicator>();
            var slimeDefinition = actor.GetComponent<Identifiable>().identType.TryCast<SlimeDefinition>();
            if (slimeAppearanceApplicator != null)
            {
                var currentAppearance = slimeAppearanceApplicator.Appearance;
                if (slimeDefinition != null && currentAppearance != null)
                {
                    if (currentAppearance == slimeDefinition.RadiantBase)
                        radiancy = ActorAppearanceType.BaseRadiant;
                    else if (currentAppearance == slimeDefinition.RadiantLargo0)
                        radiancy = ActorAppearanceType.LargoRadiant0;
                    else if (currentAppearance == slimeDefinition.RadiantLargo1)
                        radiancy = ActorAppearanceType.LargoRadiant1;
                    else if (firstSet == SlimeAppearance.AppearanceSaveSet.NONE)
                        firstSet = currentAppearance.SaveSet;
                }
            }

            var radiancyFromModel = SlimeRadiancy.Of(slimeModel);

            if (radiancyFromModel != ActorAppearanceType.Default)
                radiancy = radiancyFromModel;

            packet.PrimaryAppearance = firstSet;
            packet.SecondaryAppearance = secondSet;
            packet.Radiancy = (byte)radiancy;
        }
        else
        {
            var sprinkle = actor.GetComponent<RandomMaterial>();
            if (sprinkle != null)
            {
                packet.SpawnType = (byte)ActorSpawnType.Sprinkle;

                var materialName = sprinkle._renderers
                    .Select(r => r.sharedMaterial?.name.Replace(" (Instance)", ""))
                    .FirstOrDefault();

                if (Enum.TryParse(materialName, out SprinkleMaterialType type))
                    packet.MaterialIndex = (byte)type;
            }
        }

        Main.SendToAllOrServer(packet);
    }

    public static void Postfix(GameObject __result, GameObject original, SceneGroup sceneGroup,
        Look appearance = Look.NONE, Look secondAppearance = Look.NONE)
    {
        if (HandlingPacket) return;

        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        
        if (NetworkDroneManager.IsDroneModel(__result.GetComponent<IdentifiableActor>()._model)) return;

        var networkActor = __result.AddComponent<NetworkActor>();
        networkActor.LocallyOwned = true;
        NetworkActorManager.Owners.Record(__result.GetComponent<IdentifiableActor>()._model.actorId.Value, LocalID, 0);

        var actorType = NetworkActorManager.GetPersistentID(original.GetComponent<Identifiable>().identType);
        var persistentScene = NetworkSceneManager.PersistentIdOf(sceneGroup);

        ActorManager.Actors[__result.GetComponent<IdentifiableActor>()._model.actorId.Value] =
            __result.GetComponent<IdentifiableActor>()._model;

        StartCoroutine(AnnounceSpawn(__result, actorType, (byte)persistentScene, appearance, secondAppearance));
    }
}