using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Drone;
using SR2MP.Packets.Loading;
using SR2MP.Shared.Utils;

namespace SR2MP.Shared.Managers;

internal sealed partial class NetworkActorManager
{
    private bool TryGadgetType(int typeId, long actorId, string noun, out IdentifiableType type)
    {
        if (ActorTypes.TryGetValue(typeId, out type!)) return true;

        SrLogger.LogWarning($"Tried to spawn {noun} with an invalid type!\n\tActor {actorId}: type_{typeId}");

        return false;
    }

    private static void Settle(GadgetModel model, double chargeup, bool resetCharge = true)
    {
        if (resetCharge)
        {
            model.waitForChargeupTime = chargeup;
            NetworkGadgetManager.ReSetChargeup(model, chargeup);
        }

        NetworkGadgetManager.EnsureGadgetLinked(model);
        NetworkGadgetManager.CheckPendingGadgetLink(model);
    }

    private static GadgetModel? PlaceGadget(IdentifiableType type, InitialActorsPacket.ActorBase data, out GameObject gadget,
        Action<GadgetModel>? configure = null)
    {
        var scene = NetworkSceneManager.GetSceneGroup(data.Scene);

        return NetworkGadgetManager.CreateNetworkGadget(type, new ActorId(data.ActorId), scene, data.Position, data.Rotation,
            out gadget, configure);
    }

    private bool TrySpawnNetworkGadget(ActorId actorId, Vector3 position, Quaternion rotation, int typeId, int sceneId,
        out IdentifiableModel? identModel, double chargeupTime = 0)
    {
        identModel = null;

        if (!TryGadgetType(typeId, actorId.Value, "gadget", out var type)) return false;
        if (!FreeActorIdForGadget(actorId, type)) return false;

        var sceneGroup = NetworkSceneManager.GetSceneGroup(sceneId);
        var model = NetworkGadgetManager.CreateNetworkGadget(type, actorId, sceneGroup, position, rotation, out _);

        if (model == null) return false;

        if (chargeupTime > 0)
        {
            model.waitForChargeupTime = chargeupTime;
            NetworkGadgetManager.ReSetChargeup(model, chargeupTime);
        }

        if (model.TryCast<DroneStationGadgetModel>() is { } station)
            StartCoroutine(NetworkDroneManager.EnsureStation(station));

        Settle(model, chargeupTime, resetCharge: false);

        identModel = model.TryCast<IdentifiableModel>();

        return true;
    }

    private bool TrySpawnInitialGadget(InitialActorsPacket.ActorBase data, out IdentifiableModel? identifiable)
    {
        identifiable = null;

        var actorId = new ActorId(data.ActorId);

        if (!TryGadgetType(data.ActorTypeId, data.ActorId, "gadget", out var type)) return false;
        if (!FreeActorIdForGadget(actorId, type)) return false;

        switch (data)
        {
            case InitialActorsPacket.DroneStation station: return TrySpawnInitialDroneStation(station, out identifiable);
            case InitialActorsPacket.AmmoLinkedGadget ammo: return TrySpawnInitialAmmoGadget(ammo, out identifiable);
            case InitialActorsPacket.LinkedGadget linked: return TrySpawnInitialLinkedGadget(linked, out identifiable);
        }

        var model = PlaceGadget(type, data, out _);

        if (model == null) return false;

        identifiable = model.TryCast<IdentifiableModel>();

        if (data is InitialActorsPacket.Gadget gadget)
            Settle(model, gadget.ChargeupTime);
        else
            Settle(model, 0, resetCharge: false);

        return true;
    }

    private bool TrySpawnInitialLinkedGadget(InitialActorsPacket.LinkedGadget data, out IdentifiableModel? identifiable)
    {
        identifiable = null;

        if (!TryGadgetType(data.ActorTypeId, data.ActorId, "linked gadget", out var type)) return false;

        var model = PlaceGadget(type, data, out _);

        if (model == null) return false;

        identifiable = model.Cast<IdentifiableModel>();

        Settle(model, data.ChargeupTime);

        return true;
    }

    private bool TrySpawnInitialDroneStation(InitialActorsPacket.DroneStation data, out IdentifiableModel? identifiable)
    {
        identifiable = null;

        if (!TryGadgetType(data.ActorTypeId, data.ActorId, "drone", out var type)) return false;

        NetworkDroneManager.RemoveStationDrone(new ActorId(data.ActorId));

        DroneStationGadgetModel? station = null;

        PlaceGadget(type, data, out var gadget, model =>
        {
            station = model.TryCast<DroneStationGadgetModel>();

            if (station != null) ConfigureStation(station, data);
        });

        if (station == null)
        {
            SrLogger.LogWarning($"Drone station gadget {data.ActorId} did not create a DroneStationGadgetModel!");
            return false;
        }

        identifiable = station.Cast<IdentifiableModel>();

        if (gadget) gadget.GetComponent<DroneStation>()?.SetModel(station.Cast<GadgetModel>());

        station.waitForChargeupTime = data.ChargeupTime;
        NetworkGadgetManager.ReSetChargeup(station.TryCast<GadgetModel>(), data.ChargeupTime);

        StartCoroutine(NetworkDroneManager.SetupInitialStation(station, data));

        return true;
    }

    private void ConfigureStation(DroneStationGadgetModel station, InitialActorsPacket.DroneStation data)
    {
        var scene = SceneContext.Instance;

        station._type = data.Kind;
        station.SetEnergy(scene.TimeDirector, 0.8333f, data.Energy);
        station.IsDroneAtStation._value = data.Docked;
        station._taskData = new DroneTaskData
        {
            SinkType = data.Task.SinkKind,
            SourceType = data.Task.SourceKind,
            TargetType = data.Task.TargetKind,
            TargetIdentType = ActorTypes[data.Task.TargetTypeId]
        };

        if (station._type == DroneType.RANCH_DRONE)
            station.InitializeForRancher(scene.DroneDirector);
        else
            station.InitializeForExplorer(scene.DroneDirector, scene.TimeDirector, scene.DroneDirector.GetStationAreaResources(station));

        station.Initialized = true;
    }

    private bool TrySpawnInitialAmmoGadget(InitialActorsPacket.AmmoLinkedGadget data, out IdentifiableModel? identifiable)
    {
        identifiable = null;

        if (!TryGadgetType(data.ActorTypeId, data.ActorId, "ammo gadget", out var type)) return false;

        var model = PlaceGadget(type, data, out _, created =>
        {
            if (created.TryCast<WarpDepotModel>(out var depot))
                depot.ammo = data.Stored.ToGameAmmo()._ammoModel;
            else if (created.TryCast<LinkedCannonModel>(out var cannon))
                cannon.Ammo = data.Stored.ToGameAmmo()._ammoModel;
        });

        if (model == null) return false;

        identifiable = model.Cast<IdentifiableModel>();

        model.waitForChargeupTime = data.ChargeupTime;
        NetworkGadgetManager.ReSetChargeup(model, data.ChargeupTime);

        return true;
    }
}