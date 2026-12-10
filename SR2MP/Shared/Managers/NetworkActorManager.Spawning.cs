using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Components.Actor;
using SR2MP.Packets.Actor;
using SR2MP.Packets.Loading;
using Unity.Mathematics;

namespace SR2MP.Shared.Managers;

internal sealed partial class NetworkActorManager
{
    private const int RockPlortTypeId = 25;

    /// <summary>
    /// The actor type for an id, or false when the world has no such type or it can't spawn
    /// </summary>
    private bool TryResolveType(int typeId, ActorId actorId, string noun, out IdentifiableType type)
    {
        if (Main.RockPlortBug) typeId = RockPlortTypeId;

        if (ActorTypes.TryGetValue(typeId, out type!)) return true;

        SrLogger.LogWarning($"Tried to spawn {noun} with an invalid type!\n\tActor {actorId.Value}: type_{typeId}");

        return false;
    }

    /// <summary>
    /// Whether an actor of this type can exist
    /// </summary>
    private bool CanSpawn(IdentifiableType type, ActorId actorId) => type.prefab && !ActorIDAlreadyInUse(actorId);

    private static void Record(IdentifiableModel model, ActorId actorId, IdentifiableType type)
    {
        GameState.identifiables[actorId] = model;

        if (!GameState.identifiablesByIdent.TryGetValue(type, out var sameType))
        {
            sameType = new CppCollections.List<IdentifiableModel>();
            GameState.identifiablesByIdent.Add(type, sameType);
        }

        sameType.Add(model);
    }

    /// <summary>
    /// Makes the object for a model, null when the region isn't loaded
    /// </summary>
    private static GameObject? Materialise(IdentifiableModel model, ActorId actorId, Vector3 position, Quaternion rotation,
        out NetworkActor? network)
    {
        HandlingPacket = true;
        var body = InstantiationHelpers.InstantiateActorFromModel(model.Cast<ActorModel>());
        HandlingPacket = false;

        if (!body)
        {
            network = null;
            return null;
        }

        network = body.AddComponent<NetworkActor>();
        network.LocallyOwned = false;
        network.previousPosition = network.nextPosition = position;
        network.previousRotation = network.nextRotation = rotation;

        body.transform.position = position;
        ActorManager.Actors[actorId.Value] = model;

        return body;
    }

    public bool TrySpawnNetworkActor(
        ActorId actorId, Vector3 position, Quaternion rotation, int typeId, int sceneId, out IdentifiableModel? model,
        SlimeAppearance.AppearanceSaveSet firstAppearance = SlimeAppearance.AppearanceSaveSet.NONE,
        SlimeAppearance.AppearanceSaveSet secondAppearance = SlimeAppearance.AppearanceSaveSet.NONE,
        float4 emotions = default, bool sleeping = false, double chargeupTime = 0)
    {
        model = null;

        if (!TryResolveType(typeId, actorId, "actor", out var type)) return false;
        if (!type.prefab) return false;

        if (type.IsGadget())
            return TrySpawnNetworkGadget(actorId, position, rotation, typeId, sceneId, out model, chargeupTime);

        if (ActorIDAlreadyInUse(actorId)) return false;

        var sceneGroup = NetworkSceneManager.GetSceneGroup(sceneId);

        model = GameState.CreateActorModel(actorId, type, sceneGroup, position, rotation).TryCast<IdentifiableModel>();

        if (model == null) return false;

        var slime = model.TryCast<SlimeModel>();

        if (slime != null)
        {
            slime.firstAppearanceSaveSet = firstAppearance;
            slime.secondAppearanceSaveSet = secondAppearance;
            slime.Emotions = emotions;
            slime.isSleeping = sleeping;
        }

        Record(model, actorId, type);

        if (Materialise(model, actorId, position, rotation, out _) is not { } body) return true;

        if (slime != null) StartCoroutine(EnsureSlimeAppearance(slime));

        body.GetComponent<ResourceCycle>()?.AttachToNearest();

        return true;
    }

    public bool TrySpawnInitialActor(InitialActorsPacket.ActorBase actorData, out IdentifiableModel? model)
    {
        model = null;

        var actorId = new ActorId(actorData.ActorId);

        if (!TryResolveType(actorData.ActorTypeId, actorId, "actor", out var type)) return false;

        if (type.IsGadget()) return TrySpawnInitialGadget(actorData, out model);

        switch (actorData)
        {
            case InitialActorsPacket.Slime slime: return TrySpawnInitialSlime(slime, out model);
            case InitialActorsPacket.Plort plort: return TrySpawnInitialPlort(plort, out model);
            case InitialActorsPacket.Resource resource: return TrySpawnInitialResource(resource, out model);
            case InitialActorsPacket.Sprinkle sprinkle: return TrySpawnInitialSprinkle(sprinkle, out model);
        }

        if (!CanSpawn(type, actorId)) return false;

        var scene = NetworkSceneManager.GetSceneGroup(actorData.Scene);

        model = GameState.CreateActorModel(actorId, type, scene, actorData.Position, actorData.Rotation).TryCast<IdentifiableModel>();

        if (model == null) return false;

        Record(model, actorId, type);
        Materialise(model, actorId, actorData.Position, actorData.Rotation, out _);

        return true;
    }

    private bool TrySpawnInitialSlime(InitialActorsPacket.Slime data, out IdentifiableModel? model)
    {
        model = null;

        var actorId = new ActorId(data.ActorId);

        if (!TryResolveType(data.ActorTypeId, actorId, "actor", out var type)) return false;
        if (!CanSpawn(type, actorId)) return false;

        var scene = NetworkSceneManager.GetSceneGroup(data.Scene);

        model = GameState.CreateSlimeActorModel(actorId, type.Cast<SlimeDefinition>(), scene, data.Position, data.Rotation)
            .TryCast<IdentifiableModel>();

        if (model == null) return false;

        var slime = model.Cast<SlimeModel>();

        slime.Emotions = data.Emotions;
        slime.isSleeping = data.Sleeping;
        slime.firstAppearanceSaveSet = data.PrimaryAppearance;
        slime.secondAppearanceSaveSet = data.SecondaryAppearance;

        Record(model, actorId, type);

        if (Materialise(model, actorId, data.Position, data.Rotation, out _) == null) return true;

        if (data.Radiancy != (int)ActorAppearanceType.Default)
            ApplyRadiancy(slime, (ActorAppearanceType) data.Radiancy);

        StartCoroutine(EnsureSlimeAppearance(slime));

        return model != null;
    }

    private bool TrySpawnInitialPlort(InitialActorsPacket.Plort data, out IdentifiableModel? model)
    {
        model = default;

        var actorId = new ActorId(data.ActorId);

        if (!TryResolveType(data.ActorTypeId, actorId, "actor", out var type)) return false;
        if (!CanSpawn(type, actorId)) return false;

        var scene = NetworkSceneManager.GetSceneGroup(data.Scene);

        model = GameState.CreateActorModel(actorId, type, scene, data.Position, data.Rotation).TryCast<IdentifiableModel>();

        if (model == null) return false;

        var plort = model.TryCast<PlortModel>();

        if (plort == null)
        {
            SrLogger.LogWarning($"Plort Actor failed to initialize: Did not create a PlortModel successfully.\n\tActor ID: {actorId},\n\tIdentifiable Type: {type.name}");
            return false;
        }

        plort.destroyTime = data.DestroyTime;

        Record(model, actorId, type);

        var body = Materialise(model, actorId, data.Position, data.Rotation, out _);

        if (body == null) return true;

        var shield = body.GetComponent<PlortInvulnerability>();

        if (!shield) return true;

        shield.IsInvulnerable = data.Invulnerable;
        shield.InvulnerabilityPeriod = data.InvulnerablePeriod;

        return model != null;
    }

    private static bool ReportResourceFailure(ActorId actorId, string typeName)
    {
        SrLogger.LogWarning($"Resource Actor failed to initialize: Did not create any models successfully.\n\tActor ID: {actorId},\n\tIdentifiable Type: {typeName}");

        return false;
    }

    private bool TrySpawnInitialResource(InitialActorsPacket.Resource data, out IdentifiableModel? model)
    {
        model = default;

        var actorId = new ActorId(data.ActorId);

        if (!TryResolveType(data.ActorTypeId, actorId, "actor", out var type)) return false;
        if (!CanSpawn(type, actorId)) return false;

        var scene = NetworkSceneManager.GetSceneGroup(data.Scene);

        model = GameState.CreateActorModel(actorId, type, scene, data.Position, data.Rotation).TryCast<IdentifiableModel>();

        if (model is null)
            return ReportResourceFailure(actorId, type.name);

        var produce = model.TryCast<ProduceModel>();

        if (produce == null)
        {
            SrLogger.LogWarning($"Resource Actor failed to initialize: Did not create a ProduceModel successfully.\n\tActor ID: {actorId},\n\tIdentifiable Type: {type.name}");
            return false;
        }

        produce.destroyTime = data.DestroyTime;
        produce.state = data.ResourceState;
        produce.progressTime = data.ProgressTime;

        Record(model, actorId, type);

        var body = Materialise(model, actorId, data.Position, data.Rotation, out var network);

        if (body == null) return true;

        var cycle = body.GetComponent<ResourceCycle>();

        if (cycle == null) return true;

        if (data.JointIndex >= 0 && FindSpawnJoint(data) is { } joint)
        {
            HandlingPacket = true;
            cycle.Attach(joint);
            HandlingPacket = false;

            produce.state = data.ResourceState;
            produce.progressTime = data.ProgressTime;
        }

        if (data.ResourceState == ResourceCycle.State.UNRIPE)
        {
            if (cycle._vacuumable) cycle._vacuumable.enabled = false;
        }
        else
        {
            network!.SetResourceState(data.ResourceState, data.ProgressTime, true);
        }

        network!.ApplyResourceScale(data.Scale > 0f ? data.Scale : NetworkActor.ScaleForState(data.ResourceState));

        return true;
    }

    private static Joint? FindSpawnJoint(InitialActorsPacket.Resource data)
    {
        if (!string.IsNullOrEmpty(data.PlotID))
        {
            if (!GameState.landPlots.TryGetValue(data.PlotID, out var plot) || !plot.gameObj) return null;

            return JointOf(plot.gameObj.GetComponentInChildren<SpawnResource>(), data.JointIndex);
        }

        foreach (var spawner in Object.FindObjectsOfType<SpawnResource>())
        {
            if (Vector3.Distance(spawner.transform.position, data.SpawnerPosition) >= 0.1f) continue;

            return JointOf(spawner, data.JointIndex);
        }

        return null;
    }

    private static Joint? JointOf(SpawnResource? spawner, int index)
        => spawner != null && index < spawner.SpawnJoints.Count ? spawner.SpawnJoints[index] : null;

    private bool TrySpawnInitialSprinkle(InitialActorsPacket.Sprinkle data, out IdentifiableModel? model)
    {
        model = null;

        var actorId = new ActorId(data.ActorId);

        if (!TryResolveType(data.ActorTypeId, actorId, "sprinkle", out var type)) return false;
        if (!CanSpawn(type, actorId)) return false;

        var scene = NetworkSceneManager.GetSceneGroup(data.Scene);

        model = GameState.CreateActorModel(actorId, type, scene, data.Position, data.Rotation).TryCast<IdentifiableModel>();

        if (model == null) return false;

        Record(model, actorId, type);

        if (Materialise(model, actorId, data.Position, data.Rotation, out _) is { } body)
            StartCoroutine(ApplySprinkleMaterial(body, (SprinkleMaterialType) data.MaterialIndex));

        return true;
    }
}