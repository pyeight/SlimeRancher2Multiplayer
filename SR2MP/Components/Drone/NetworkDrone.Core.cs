using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using Il2CppMonomiPark.SlimeRancher.Drone;
using Il2CppMonomiPark.SlimeRancher.Regions;
using JetBrains.Annotations;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;
using Starlight.Storage;

namespace SR2MP.Components.Drone;

[InjectIntoIL]
internal sealed partial class NetworkDrone : MonoBehaviour
{
    public static readonly Dictionary<long, NetworkDrone> Drones = new();

    private RanchDrone? ranchDrone;
    private ExplorerDrone? explorerDrone;
    private ExplorerDroneMovementManager? explorerMovement;
    private RegionMember? regionMember;
    private Rigidbody? rigidbody;

    public bool LocallyOwned { get; set; }
    public bool IsHibernated { get; private set; }
    public string CurrentOwnerId => NetworkDroneManager.Owners.OwnerOf(StationId);

    /// <summary>
    /// Whether another player owns the drone and is still sending updates
    /// </summary>
    public bool HasLiveOwner => !string.IsNullOrEmpty(CurrentOwnerId)
                                && CurrentOwnerId != LocalID
                                && PlayerManager.CheckPlayerExists(CurrentOwnerId);

    private long stationId;
    private bool registered;
    private bool pendingInitialClaim;
    private bool cachedLocallyOwned;
    private float syncTimer = Timers.ActorTimer;

    public long StationId
    {
        get
        {
            if (stationId != 0)
                return stationId;

            if (ranchDrone?._model != null)
                stationId = ranchDrone._model.StationId.Value;
            else if (explorerDrone?._model != null)
                stationId = explorerDrone._model.StationId.Value;

            return stationId;
        }
    }

    [UsedImplicitly]
    public void Awake()
    {
        ranchDrone = GetComponent<RanchDrone>();
        explorerDrone = GetComponent<ExplorerDrone>();
        regionMember = GetComponent<RegionMember>();
        rigidbody = GetComponent<Rigidbody>();

        if (explorerDrone != null)
            explorerMovement = GetComponentInChildren<ExplorerDroneMovementManager>(true);

        LocallyOwned = Main.Server.IsRunning;
        cachedLocallyOwned = LocallyOwned;
    }

    public void Start()
    {
        SetupHibernationEvent();

        if (Main.Client.IsConnected && !LocallyOwned && string.IsNullOrEmpty(CurrentOwnerId) && !IsHibernated)
            pendingInitialClaim = true;

        RegisterDrone();
    }

    private void RegisterDrone()
    {
        if (registered || StationId == 0)
            return;

        if (Drones.TryGetValue(StationId, out var existingStation) && existingStation && existingStation != this)
        {
            SrLogger.LogDebug($"Destroying duplicate drone for station {StationId}");

            HandlingPacket = true;
            try { Destroyer.DestroyAny(gameObject, "SR2MP.ReplaceDrone"); }
            catch { Destroy(gameObject); }
            HandlingPacket = false;

            return;
        }

        Drones[StationId] = this;
        registered = true;

        if (regionMember == null)
        {
            var stationModel = GetStationModel();
            var stationObj = stationModel?.GetGameObject();

            if (stationObj)
                regionMember = stationObj!.GetComponentInChildren<RegionMember>();

            SetupHibernationEvent();
        }

        var knownOwner = CurrentOwnerId;

        if (knownOwner.Length > 0)
        {
            LocallyOwned = knownOwner == LocalID;
            pendingInitialClaim = false;
        }
        else if (Main.Server.IsRunning)
        {
            NetworkDroneManager.Owners.Record(StationId, LocalID, 0);
        }
        else if (pendingInitialClaim)
        {
            pendingInitialClaim = false;
            ClaimOwnership();
        }

        ApplyState(LocallyOwned);
        cachedLocallyOwned = LocallyOwned;
    }

    private void SetupHibernationEvent()
    {
        if (regionMember == null)
            return;

        try
        {
            regionMember.add_BeforeHibernationChanged(
                Il2CppSystem.Delegate.CreateDelegate(
                    Il2CppSystem.Type.GetType("MonomiPark.SlimeRancher.Regions.RegionMember")
                        .GetEvent("BeforeHibernationChanged").EventHandlerType,
                    Cast<Il2CppSystem.Object>(),
                    nameof(OnHibernationChanged),
                    true
                ).Cast<RegionMember.OnHibernationChange>()
            );
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Failed to add drone hibernation event: {ex.Message}");
        }
    }

    private const float ReleaseAfter = 1f;
    private float asleepSince = -1f;

    public void OnHibernationChanged(bool hibernating)
    {
        IsHibernated = hibernating;
        asleepSince = hibernating ? UnityEngine.Time.unscaledTime : -1f;

        if (DevMode)
            SrLogger.LogMessage($"Drone {StationId}: hibernation changed to {hibernating} (owner: '{CurrentOwnerId}', locally owned: {LocallyOwned})");

        if (hibernating)
        {
            if (LocallyOwned)
                ContextShortcuts.StartCoroutine(ReleaseIfStillAsleep());
        }
        else if (!HasLiveOwner && NetworkActorManager.IsNearestPlayer(transform.position, CurrentOwnerId))
        {
            ClaimOwnership();
        }
    }

    [HideFromIl2Cpp]
    private IEnumerator ReleaseIfStillAsleep()
    {
        yield return new WaitForSecondsRealtime(ReleaseAfter);

        if (!this || !LocallyOwned || asleepSince < 0f || UnityEngine.Time.unscaledTime - asleepSince < ReleaseAfter) yield break;

        SendUpdate(true);
        NetworkDroneManager.GiveTo(StationId, string.Empty);
    }

    public void Update()
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected && !LocallyOwned)
            LocallyOwned = true;

        if (!registered)
        {
            RegisterDrone();
            if (!registered)
                return;
        }

        if (cachedLocallyOwned != LocallyOwned)
        {
            ApplyState(LocallyOwned);
            cachedLocallyOwned = LocallyOwned;
        }

        if (LocallyOwned)
        {
            syncTimer -= UnityEngine.Time.unscaledDeltaTime;
            if (syncTimer >= 0)
                return;

            syncTimer = Timers.ActorTimer;
            SendUpdate(false);
        }
        else
        {
            UpdateInterpolation();
        }
    }

    private void ApplyState(bool locallyOwned)
    {
        if (ranchDrone)
            ranchDrone!.enabled = locallyOwned;

        if (explorerDrone)
            explorerDrone!.enabled = locallyOwned;

        if (explorerMovement)
            explorerMovement!.enabled = locallyOwned;

        if (rigidbody)
            rigidbody!.constraints = locallyOwned ? RigidbodyConstraints.None : RigidbodyConstraints.FreezeAll;
    }

    public void ClaimOwnership()
    {
        if (DevMode)
            SrLogger.LogMessage($"Drone {StationId}: claiming ownership (was '{CurrentOwnerId}')");

        NetworkDroneManager.GiveTo(StationId, LocalID);
        SendUpdate(true);
    }

    [UsedImplicitly]
    public void OnDestroy()
    {
        if (registered && Drones.TryGetValue(stationId, out var drone) && drone == this)
            Drones.Remove(stationId);

        if (LocallyOwned && StationId != 0)
            NetworkDroneManager.GiveTo(StationId, string.Empty);
    }
}