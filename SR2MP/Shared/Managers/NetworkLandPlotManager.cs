using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Components.LandPlots;
using SR2MP.Packets.Loading;

namespace SR2MP.Shared.Managers;

internal static class NetworkLandPlotManager
{
    private static readonly Dictionary<string, InitialLandPlotsPacket.BasePlot> PendingPlots = new();
    
    static NetworkLandPlotManager()
    {
        Main.Server.OnServerStarted +=      PendingPlots.Clear;
        Main.Client.OnConnected     += _ => PendingPlots.Clear();
        Main.Client.OnDisconnected  +=      PendingPlots.Clear;
    }
    
    internal static IReadOnlyDictionary<string, InitialLandPlotsPacket.BasePlot> PendingPlotStates => PendingPlots;
    
    internal static void ApplyOrQueue(InitialLandPlotsPacket.BasePlot plot)
    {
        if (!GameState.landPlots.TryGetValue(plot.ID, out var model) || model == null)
        {
            PendingPlots[plot.ID] = plot;
            return;
        }

        Apply(model, plot);
        PendingPlots.Remove(plot.ID);
    }
    
    internal static void ApplyPendingState(string plotId)
    {
        if (PendingPlots.Count == 0) return;
        if (!PendingPlots.Remove(plotId, out var plot)) return;

        if (!GameState.landPlots.TryGetValue(plotId, out var model) || model == null)
            return;

        Apply(model, plot);
    }
    
    private static void Apply(LandPlotModel model, InitialLandPlotsPacket.BasePlot plot)
    {
        if (model.gameObj)
        {
            HandlingPacket = true;
            try
            {
                var location = model.gameObj.GetComponent<LandPlotLocation>();
                var landPlotComponent = model.gameObj.GetComponentInChildren<LandPlot>(true);
                location.Replace(landPlotComponent, GameContext.Instance.LookupDirector._plotPrefabDict[plot.Type]);

                var landPlotComponent2 = model.gameObj.GetComponentInChildren<LandPlot>(true);
                landPlotComponent2.ApplyUpgrades(plot.Upgrades.Cast<CppCollections.IEnumerable<LandPlot.Upgrade>>(), false);
            }
            finally
            {
                HandlingPacket = false;
            }
        }

        model.typeId = plot.Type;
        model.upgrades = plot.Upgrades;

        try
        {
            ApplyData(model, plot);
        }
        catch (Exception ex)
        {
            HandlingPacket = false;
            SrLogger.LogWarning($"Failed to apply {plot.Data?.GetType().Name} for {plot.ID}: {ex.Message}");
        }
    }

    private static void ApplyData(LandPlotModel model, InitialLandPlotsPacket.BasePlot plot)
    {
        switch (plot.Data)
        {
            case InitialLandPlotsPacket.GardenData { Crop: 9 }:
            {
                model.resourceGrowerDefinition = null;
                if (!model.gameObj)
                    break;

                var gardenPlot = model.gameObj.GetComponentInChildren<LandPlot>(true);
                HandlingPacket = true;
                try { gardenPlot.DestroyAttached(); }
                finally { HandlingPacket = false; }
                break;
            }

            case InitialLandPlotsPacket.GardenData garden:
            {
                var actor = ActorManager.ActorTypes[garden.Crop];
                model.resourceGrowerDefinition =
                    GameContext.Instance.AutoSaveDirector._saveReferenceTranslation._resourceGrowerTranslation
                        .RawLookupDictionary._entries.FirstOrDefault(x =>
                            x.value._primaryResourceType == actor)!.value;

                if (!model.gameObj)
                    break;

                var gardenCatcher = model.gameObj.GetComponentInChildren<GardenCatcher>();

                HandlingPacket = true;
                try
                {
                    if (gardenCatcher.CanAccept(actor))
                    {
                        var plantedObject = gardenCatcher.Plant(actor, true);

                        if (plantedObject != null)
                        {
                            var spawnResource = plantedObject.GetComponent<SpawnResource>();
                            if (spawnResource != null && spawnResource._model != null)
                            {
                                foreach (var joint in spawnResource.SpawnJoints)
                                {
                                    if (joint == null || joint.connectedBody == null)
                                        continue;

                                    Destroyer.Destroy(joint.connectedBody.gameObject, "NetworkLandPlotManager.OnDestroy");
                                }
                            }
                        }
                    }
                }
                finally
                {
                    HandlingPacket = false;
                }

                var existingNetworkGarden = model.gameObj.GetComponentInChildren<NetworkGarden>(true);
                existingNetworkGarden?.ApplyUpdate(garden.NextSpawnTime, garden.StoredWater, garden.NextSpawnRipens);

                break;
            }

            case InitialLandPlotsPacket.SiloData silo:
            {
                var ammo = silo.Ammo.ToGameAmmo();
                model.siloAmmo[SiloAmmo] = ammo._ammoModel;
                model.siloStorageIndices = Array.ConvertAll(silo.SelectedSlots.ToArray(), input => (int)input);

                if (!model.gameObj) break;

                var storage = model.gameObj.GetComponentInChildren<SiloStorage>();
                storage.Ammo = ammo;
                storage.SetModel(model);
                storage.Ammo.ApplySlotData(silo.Ammo);

                foreach (var activator in model.gameObj.GetComponentsInChildren<SiloStorageActivator>())
                    activator.OnActiveSlotChanged();

                break;
            }

            case InitialLandPlotsPacket.CoopPondData pond:
            {
                var ammoType = plot.Type == LandPlot.Id.COOP ? CoopAmmo : PlortCollectorAmmo;
                var collectorAmmo = pond.CollectorAmmo!.ToGameAmmo();
                model.siloAmmo[ammoType] = collectorAmmo._ammoModel;

                if (!model.gameObj) break;

                foreach (var pondStorage in model.gameObj.GetComponentsInChildren<SiloStorage>(true))
                {
                    if (pondStorage.AmmoSetReference.Guid != ammoType)
                        continue;

                    pondStorage.Ammo = collectorAmmo;
                    pondStorage.SetModel(model);
                    pondStorage.Ammo.ApplySlotData(pond.CollectorAmmo);
                }
                break;
            }

            case InitialLandPlotsPacket.CorralData corral:
            {
                var plortCollectorAmmo = corral.PlortCollectorAmmo.ToGameAmmo();
                model.siloAmmo[PlortCollectorAmmo] = plortCollectorAmmo._ammoModel;

                var feederAmmo = corral.AutoFeederAmmo.ToGameAmmo();
                model.siloAmmo[FeederAmmo] = feederAmmo._ammoModel;

                model.feederCycleSpeed = (SlimeFeeder.FeedSpeed)corral.AutoFeederSpeed;

                if (!model.gameObj) break;

                foreach (var corralStorage in model.gameObj.GetComponentsInChildren<SiloStorage>(true))
                {
                    switch (corralStorage.AmmoSetReference.Guid)
                    {
                        case PlortCollectorAmmo:
                            corralStorage.Ammo = plortCollectorAmmo;
                            corralStorage.SetModel(model);
                            corralStorage.Ammo.ApplySlotData(corral.PlortCollectorAmmo);
                            break;

                        case FeederAmmo:
                            corralStorage.Ammo = feederAmmo;
                            corralStorage.SetModel(model);
                            corralStorage.Ammo.ApplySlotData(corral.AutoFeederAmmo);
                            break;
                    }
                }

                var feeder = model.gameObj.GetComponentInChildren<FeederUpgrader>(true)
                    .Feeder.transform.GetChild(0).GetComponent<SlimeFeeder>();

                if (!feeder)
                {
                    SrLogger.LogError($"Feeder for {plot.ID} is null, tried to set it to {(SlimeFeeder.FeedSpeed)corral.AutoFeederSpeed}");
                    break;
                }

                HandlingPacket = true;
                try
                {
                    feeder.SetFeederSpeed((SlimeFeeder.FeedSpeed)corral.AutoFeederSpeed);
                    feeder.SetFeederSpeedIcon((SlimeFeeder.FeedSpeed)corral.AutoFeederSpeed);
                }
                finally
                {
                    HandlingPacket = false;
                }

                break;
            }

            case InitialLandPlotsPacket.IncineratorData incinerator:
            {
                var incineratorAmmo = incinerator.PlortCollectorAmmo!.ToGameAmmo();
                model.siloAmmo[PlortCollectorAmmo] = incineratorAmmo._ammoModel;
                try { model.ashUnits = incinerator.AshLevel; } catch { /* ignored */ }

                if (!model.gameObj) break;

                var incineratorStorage = model.gameObj.GetComponentInChildren<SiloStorage>(true);
                if (incineratorStorage)
                {
                    incineratorStorage.Ammo = incineratorAmmo;
                    incineratorStorage.SetModel(model);
                    incineratorStorage.Ammo.ApplySlotData(incinerator.PlortCollectorAmmo);
                }

                model.gameObj.GetComponentInChildren<FillableAshSource>().SetModel(model);
                break;
            }
        }
    }
}