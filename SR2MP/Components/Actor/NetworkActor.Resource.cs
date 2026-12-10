using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using MelonLoader;
using SR2MP.Packets.Actor;
using SR2MP.Shared.Managers;

namespace SR2MP.Components.Actor;

internal sealed partial class NetworkActor
{
    private ResourceCycle.State? prevResourceState;

    private bool hasKnownResourceState;
    private double knownProgressTime;
    private ResourceCycle.State knownResourceState;
    
    private const float UnripeScale = 0.33f;
    private const float FullScale = 1f;
    private const float RipenScaleTime = 4f;
    
    private const float ScaleTolerance = 0.02f;

    // ResourceCycle.VIBRATE_AMPLITUDE
    private const float VibrationAmplitude = 0.033f;
    
    private int shake;
    
    internal static float ScaleForState(ResourceCycle.State state)
        => state == ResourceCycle.State.UNRIPE ? UnripeScale : FullScale;
    
    // Non-owners should not cache double.MaxValue as progress time,
    // causes problems on gaining ownership if the cache does not update
    internal static bool IsResourceFrozen(double progress) => progress > 1e300 || double.IsInfinity(progress);

    internal bool IsRotten => isResource && cycle?._model != null && cycle._model.state == ResourceCycle.State.ROTTEN;

    private void UpdateResourceState()
    {
        if (!isResource || cycle == null || cycle._model == null)
            return;

        if (LocallyOwned)
        {
            if (cycle._model.state is ResourceCycle.State.UNRIPE or ResourceCycle.State.EDIBLE)
                RescaleResource();

            return;
        }

        if (cycle._model.state == ResourceCycle.State.ROTTEN)
        {
            DespawnRottenResource();
            return;
        }

        RescaleResource();

        if (ShouldUpdateResourceState)
        {
            ShouldUpdateResourceState = false;
        }
        else
        {
            // Cache the real progress before freezing
            var current = cycle._model.progressTime;
            if (!IsResourceFrozen(current))
            {
                knownProgressTime = current;
                knownResourceState = cycle._model.state;
                hasKnownResourceState = true;
            }

            cycle._model.progressTime = double.MaxValue;
        }
    }

    private void DespawnRottenResource()
    {
        if (IsDestroyed)
            return;

        try
        {
            var actorId = ActorId;
            if (actorId.Value != 0)
                ActorManager.Actors.Remove(actorId.Value);

            IsDestroyed = true;
            Destroyer.DestroyAny(gameObject, "SR2MP.RottenCleanup");
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"KillRottenResource error: {ex.Message}");
        }
    }

    private void RestoreStateOnOwnership()
    {
        if (!isResource || cycle?._model == null)
            return;

        if (hasKnownResourceState && !IsResourceFrozen(knownProgressTime))
        {
            SrLogger.LogGarden($"Resource {ActorId.Value}: resuming ripening on ownership (state={knownResourceState}, progressTime={knownProgressTime})");
            SetResourceState(knownResourceState, knownProgressTime, force: true);
            return;
        }
        
        // Invalid cache, reset it to the current time
        if (IsResourceFrozen(cycle._model.progressTime))
        {
            var now = SceneContext.Instance.TimeDirector.WorldTime();
            if (GardenLogging)
                SrLogger.LogWarning($"Resource {ActorId.Value}: no cached progress on ownership, resetting time (worldTime={now})");
            cycle._model.progressTime = now;
        }
    }

    private void HandleCycleReleasing()
    {
        if (CycleReleasing != cachedCycleReleasing && CycleReleasing == true)
        {
            var actorId = ActorId;

            if (actorId.Value != 0)
            {
                NetworkActorManager.ClaimOwnership(actorId);
                
                Main.SendToAllOrServer(new ResourceShakePacket
                {
                    ActorId  = actorId,
                    Duration = cycle!.ReleasePrepTime
                });
            }
        }

        cachedCycleReleasing = CycleReleasing;
    }

    /// <summary>
    /// Applies the wobble while a resource is being harvested
    /// </summary>
    internal void ShakeForRelease(float duration)
    {
        if (!cycle?.ToShake || duration <= 0f)
            return;

        MelonCoroutines.Start(ShakeRoutine(++shake, duration));
    }

    [HideFromIl2Cpp]
    private IEnumerator ShakeRoutine(int generation, float duration)
    {
        var toShake = cycle!.ToShake;
        var origin  = cycle._toShakeDefaultPos;
        var elapsed = 0f;

        while (elapsed < duration && toShake && generation == shake)
        {
            toShake.localPosition = origin + (UnityEngine.Random.insideUnitSphere * VibrationAmplitude);

            elapsed += UnityEngine.Time.deltaTime;
            yield return null;
        }

        if (toShake)
            toShake.localPosition = origin;
    }

    private void RescaleResource()
    {
        if (cycle?._model == null || cycle._defaultScale.x <= 0f)
            return;

        var target = ScaleForState(cycle._model.state);
        var ratio  = GetResourceScaleRatio();

        if (Mathf.Abs(ratio - target) <= ScaleTolerance)
            return;

        var step = (FullScale - UnripeScale) / RipenScaleTime * UnityEngine.Time.deltaTime;

        ApplyResourceScale(Mathf.MoveTowards(ratio, target, step));
    }

    private float GetResourceScaleRatio()
    {
        if (cycle == null || cycle._defaultScale.x <= 0f)
            return 1f;

        return transform.localScale.x / cycle._defaultScale.x;
    }

    internal void ApplyResourceScale(float ratio)
    {
        if (cycle == null || cycle._defaultScale.x <= 0f)
            return;

        if (ratio <= 0f)
            ratio = ScaleForState(cycle._model?.state ?? ResourceCycle.State.RIPE);

        transform.localScale = cycle._defaultScale * ratio;
    }

    public void SetResourceState(ResourceCycle.State state, double progress, bool force = false)
    {
        if (cycle == null)
            return;

        ShouldUpdateResourceState = true;

        knownResourceState = state;
        
        // Do not cache the frozen state
        if (!IsResourceFrozen(progress))
        {
            knownProgressTime = progress;
            hasKnownResourceState = true;

            if (cycle._model != null)
                cycle._model.progressTime = progress;
        }

        if (!force && prevResourceState == state)
            return;

        prevResourceState = state;

        try
        {
            if (cycle._model != null)
                cycle._model.state = state;

            ApplyResourceStateChanges(state);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"SetResourceState error: {ex}");
        }
    }

    private void ApplyResourceStateChanges(ResourceCycle.State state)
    {
        switch (state)
        {
            case ResourceCycle.State.UNRIPE:
                HandleUnripeState();
                break;
            case ResourceCycle.State.RIPE:
                HandleRipeState();
                break;
            case ResourceCycle.State.EDIBLE:
                HandleEdibleState();
                break;
            case ResourceCycle.State.ROTTEN:
                cycle!.SetRotten(false);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, null);
        }
    }

    private void HandleUnripeState()
    {
        ApplyResourceScale(UnripeScale);

        if (!cycle) return;
        
        if (cycle!._vacuumable)
            cycle._vacuumable.enabled = false;

        if (rigidbody && cycle._joint != null)
            rigidbody.isKinematic = true;
    }

    private void HandleRipeState()
    {
        if (cycle!._vacuumable)
            cycle._vacuumable.enabled = true;

        if (gameObject.transform.localScale.x < cycle._defaultScale.x)
            gameObject.transform.localScale = cycle._defaultScale;

        if (cycle._joint == null)
            return;

        if (rigidbody)
        {
            rigidbody.isKinematic = false;
            rigidbody.WakeUp();
        }

        cycle.DetachFromJoint();
    }

    private void HandleEdibleState()
    {
        if (gameObject.transform.localScale.x < cycle!._defaultScale.x - ScaleTolerance)
            ApplyResourceScale(FullScale);

        if (cycle!._vacuumable)
        {
            cycle._vacuumable.enabled = true;
            cycle._vacuumable.Pending = false;
        }

        if (rigidbody)
        {
            rigidbody.isKinematic = false;
            rigidbody.WakeUp();
        }

        if (cycle._joint != null)
            cycle.DetachFromJoint();

        cycle._preparingToRelease = false;

        if (cycle.ToShake)
            cycle.ToShake.localPosition = cycle._toShakeDefaultPos;
    }
}