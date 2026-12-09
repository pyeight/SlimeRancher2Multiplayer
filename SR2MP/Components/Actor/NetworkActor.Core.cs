using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Player.CharacterController;
using Il2CppMonomiPark.SlimeRancher.Regions;
using Il2CppMonomiPark.SlimeRancher.Slime;
using JetBrains.Annotations;
using SR2MP.Packets.Actor;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;
using Starlight.Storage;
using Delegate = Il2CppSystem.Delegate;
using Type = Il2CppSystem.Type;

namespace SR2MP.Components.Actor;

[InjectIntoIL]
internal sealed partial class NetworkActor : MonoBehaviour
{
    public  RegionMember? RegionMember;
    private Identifiable identifiable;
    private ResourceCycle? cycle;
    private Rigidbody rigidbody;
    private SlimeEmotions emotions;
    private PlortModel? plortModel;

    public float SyncTimer = Timers.ActorTimer;
    public bool  ShouldUpdateResourceState;
    public bool  IsValid = true;
    public bool  IsDestroyed;
    public byte  AttemptedGetIdentifiable;
    public bool  CachedLocallyOwned;
    public string CurrentOwnerId => NetworkActorManager.Owners.OwnerOf(ActorId.Value);

    private bool? CycleReleasing => cycle?._preparingToRelease;
    private bool? cachedCycleReleasing;

    private Vector3 savedVelocity;

    internal Vector3 Velocity => savedVelocity;
    internal float AppearedAt { get; private set; }

    internal bool isSlime;
    internal bool isResource;
    internal bool isPlort;

    public ActorId ActorId
    {
        get
        {
            if (IsDestroyed)
            {
                IsValid = false;
                return new ActorId(0);
            }

            if (identifiable != null)
                return GetActorIdSafe();

            if (AttemptedGetIdentifiable >= 10)
            {
                SrLogger.LogWarning("Failed to get Identifiable after 10 attempts");
                IsValid = false;
                return new ActorId(0);
            }

            try
            {
                identifiable = GetComponent<Identifiable>();
                AttemptedGetIdentifiable++;
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Failed to get Identifiable component: {ex.Message}");
                AttemptedGetIdentifiable++;
                IsValid = false;
                return new ActorId(0);
            }

            return identifiable ? GetActorIdSafe() : new ActorId(0);
        }
    }

    private ActorId GetActorIdSafe()
    {
        try
        {
            return identifiable.GetActorId();
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Failed to get ActorId: {ex.Message}");
            IsValid = false;
            return new ActorId(0);
        }
    }

    public bool LocallyOwned { get; set; }

    private void CacheComponents()
    {
        emotions     = GetComponent<SlimeEmotions>();
        rigidbody    = GetComponent<Rigidbody>();
        identifiable = GetComponent<Identifiable>();
        cycle        = GetComponent<ResourceCycle>();
        RegionMember = GetComponent<RegionMember>();

        InitializeLabyrinthComponents();
        InitializeTimers();
        InitializeSlimeAi();
    }
    
    public void Start()
    {
        try
        {
            if (GetComponent<Gadget>() || GetComponent<SRCharacterController>())
            {
                Destroy(obj: this);
                return;
            }

            CacheComponents();
            AppearedAt = UnityEngine.Time.unscaledTime;

            if ((Main.Server.IsRunning || Main.Client.IsConnected) && ActorId.Value != 0)
                LocallyOwned = CurrentOwnerId == LocalID;

            CachedLocallyOwned = LocallyOwned;

            GetActorType();

            SetRigidbodyState(LocallyOwned);
            ApplyLabyrinthSimulationGate();
            ApplyTimerGate();
            ApplySlimeAiGate();

            if (RegionMember != null)
                SetupHibernationEvent();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"NetworkActor.Start error: {ex}");
            IsValid = false;
        }
    }

    private void GetActorType()
    {
        if (ActorId.Value == 0 || !GameState.identifiables.TryGetValue(ActorId, out var identModel))
            return;

        isSlime    = identModel.TryCast<SlimeModel>()   != null;
        isResource = identModel.TryCast<ProduceModel>() != null;
        isPlort    = identModel.TryCast<PlortModel>()   != null;
    }

    private void SetupHibernationEvent()
    {
        try
        {
            var delegateType = Type.GetType("MonomiPark.SlimeRancher.Regions.RegionMember")
                ?.GetEvent("BeforeHibernationChanged")
                ?.EventHandlerType;

            if (delegateType == null)
                return;

            var hibernationDelegate = Delegate.CreateDelegate(
                delegateType,
                Cast<Il2CppSystem.Object>(),
                nameof(HibernationChanged),
                true);

            RegionMember?.add_BeforeHibernationChanged(hibernationDelegate.Cast<RegionMember.OnHibernationChange>());
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Failed to add hibernation event: {ex.Message}");
        }
    }

    private const float ReleaseAfter = 1f;
    private float asleepSince = -1f;

    [HideFromIl2Cpp]
    private IEnumerator SettleHibernationChange(bool hibernating)
    {
        asleepSince = hibernating ? UnityEngine.Time.unscaledTime : -1f;

        if (hibernating)
            yield return new WaitForSecondsRealtime(ReleaseAfter);
        else
            yield return null;

        if (!IsValid || IsDestroyed)
            yield break;

        try
        {
            var actorId = ActorId;

            if (actorId.Value == 0)
                yield break;

            if (hibernating)
            {
                var sleptThrough = asleepSince >= 0f && UnityEngine.Time.unscaledTime - asleepSince >= ReleaseAfter;

                if (sleptThrough && LocallyOwned) NetworkActorManager.Release(actorId);

                yield break;
            }

            if (LocallyOwned || NetworkActorManager.HasLiveOwner(this)) yield break;

            if (!NetworkActorManager.IsNearestPlayer(transform.position, CurrentOwnerId)) yield break;

            NetworkActorManager.ClaimOwnership(actorId);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"SettleHibernationChange error: {ex}");
            IsValid = false;
        }
    }

    public void HibernationChanged(bool value)
    {
        if (!IsValid || IsDestroyed)
            return;

        try
        {
            ContextShortcuts.StartCoroutine(SettleHibernationChange(value));
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"HibernationChanged error: {ex}");
        }
    }

    public void Update()
    {
        if (IsDestroyed)
            return;

        if (!IsValid)
        {
            IsDestroyed = true;
            Destroy(this);
            return;
        }

        try
        {
            UpdateResourceState();
            HandleOwnershipChange();
            HandleCycleReleasing();

            if (LocallyOwned)
            {
                UpdateSlimeAiOwner();
                SimulateProp(drawOwnProps ??= UpdateSlimePropsOwner);
            }
            else
            {
                RestoreSlimeAiOutsideSession();
                SimulateProp(drawShownProps ??= UpdateShownProps);
            }

            UpdateInterpolation();

            SyncTimer -= UnityEngine.Time.unscaledDeltaTime;

            if (SyncTimer >= 0)
                return;

            SyncTimer = Timers.ActorTimer;

            if (LocallyOwned)
            {
                SendStateUpdate();
                SendWorldUpdate();
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"NetworkActor.Update error: {ex}");
            IsValid = false;
        }
    }

    private void HandleOwnershipChange()
    {
        if (LocallyOwned != CachedLocallyOwned)
        {
            SetRigidbodyState(LocallyOwned);
            ApplyLabyrinthSimulationGate();
            ApplyTimerGate();
            ApplySlimeAiGate();

            if (LocallyOwned && rigidbody)
                rigidbody.velocity = savedVelocity;

            if (LocallyOwned)
            {
                RestoreStateOnOwnership();
                
                settleSendsLeft = SettleSends;
            }
        }

        CachedLocallyOwned = LocallyOwned;
    }

    private void SetRigidbodyState(bool locallyOwned)
    {
        if (rigidbody == null || IsDestroyed)
            return;

        try
        {
            rigidbody.constraints = locallyOwned
                ? RigidbodyConstraints.None
                : RigidbodyConstraints.FreezeAll;
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"SetRigidbodyState error: {ex.Message}");
        }
    }

    private void ReleaseOnLeavingZone()
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

        try
        {
            var actorId = ActorId;

            if (actorId.Value != 0)
                NetworkActorManager.Release(actorId);
        }
        catch
        {
            // ignored
        }
    }

    [UsedImplicitly]
    public void OnDestroy()
    {
        IsDestroyed = true;
        IsValid     = false;

        ResetLabyrinthToVanilla();
        ResetTimersToVanilla();
        ResetSlimeAiToVanilla();
        ClearShownProps();

        if (LocallyOwned)
        {
            if (SystemContext.Instance != null && SystemContext.Instance.SceneLoader != null && SystemContext.Instance.SceneLoader.IsSceneLoadInProgress)
            {
                ReleaseOnLeavingZone();
                return;
            }

            try
            {
                if (ActorId.Value != 0)
                {
                    ActorManager.Actors.Remove(ActorId.Value);
                    NetworkActorManager.Owners.Forget(ActorId.Value);

                    if (Main.Server.IsRunning || Main.Client.IsConnected)
                    {
                        var packet = new ActorDestroyPacket { ActorId = ActorId };
                        Main.SendToAllOrServer(packet);
                    }
                }
            }
            catch
            {
                // ignored
            }
        }
    }
}