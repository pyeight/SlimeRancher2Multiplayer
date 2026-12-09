using Il2CppInterop.Runtime.Attributes;
using Il2CppMonomiPark.SlimeRancher.Slime.Portal;
using Il2CppMonomiPark.SlimeRancher.Slime.Tangle;
using SR2MP.Packets.Actor;
using SR2MP.Shared.Utils;
using Kind = SR2MP.Packets.Actor.SlimePropsPacket.Kind;

namespace SR2MP.Components.Actor;

/// <summary>
/// Vines & portal stuff
/// </summary>
internal sealed partial class NetworkActor
{
    private const float PropTimeoutSeconds = 2f;

    private bool propSourcesFound;
    private GroundVine? vineSource;
    private TentacleGrapple? tentacleSource;
    private TarrGrowthTentacleGrapple? growthTentacleSource;
    private CreatePortals? portalSource;

    private float nextPropSend;
    private bool sentProps;

    private Dictionary<Kind, GameObject>? shownProps;
    private Dictionary<Kind, long>? propTargets;
    private float propsHeardAt;

    private SaberSlimeRoar? roarSource;
    private double lastRoarCooldown;

    private bool propsFailed;

    private Action? drawOwnProps;
    private Action? drawShownProps;

    [HideFromIl2Cpp]
    private void SimulateProp(Action draw)
    {
        if (propsFailed) return;

        try
        {
            draw();
        }
        catch (Exception ex)
        {
            propsFailed = true;
            SrLogger.LogWarning($"Slime props are not shown for slime '{ActorId.Value}': {ex.Message}");
        }
    }

    private void FindPropSources()
    {
        if (propSourcesFound) return;
        propSourcesFound = true;

        vineSource = GetComponent<GroundVine>();
        tentacleSource = GetComponent<TentacleGrapple>();
        growthTentacleSource = GetComponent<TarrGrowthTentacleGrapple>();
        portalSource = GetComponent<CreatePortals>();
        roarSource = GetComponent<SaberSlimeRoar>();

        if (roarSource) lastRoarCooldown = roarSource!._nextPossibleExplode;
    }

    private void UpdateSlimePropsOwner()
    {
        if (!isSlime || !InSession) return;

        FindPropSources();
        ClearShownProps();
        WatchForRoar();

        if (UnityEngine.Time.unscaledTime < nextPropSend) return;

        nextPropSend = UnityEngine.Time.unscaledTime + Timers.ActorTimer;

        if (!vineSource && !tentacleSource && !growthTentacleSource && !portalSource) return;

        var packet = new SlimePropsPacket { ActorId = ActorId };

        if (vineSource) Add(packet, Kind.Vine, vineSource!._activeVine, vineSource._target);
        if (tentacleSource) Add(packet, Kind.Tentacle, tentacleSource!._activeTentacle, tentacleSource._target);
        if (growthTentacleSource) Add(packet, Kind.GrowthTentacle, growthTentacleSource!._activeTentacle, growthTentacleSource._target);

        if (portalSource)
        {
            if (portalSource!._inPortal) Add(packet, Kind.PortalIn, portalSource._inPortal.gameObject, null);
            if (portalSource._outPortal) Add(packet, Kind.PortalOut, portalSource._outPortal.gameObject, null);
        }

        if (packet.ActorId.Value == 0 || (packet.Props.Count == 0 && !sentProps)) return;

        sentProps = packet.Props.Count > 0;
        Main.SendToAllOrServer(packet);
    }

    [HideFromIl2Cpp]
    private static void Add(SlimePropsPacket packet, Kind kind, GameObject? prop, GameObject? target)
    {
        if (!prop || !prop!.activeInHierarchy) return;

        var targetActor = target ? target!.GetComponent<NetworkActor>() : null;
        var transform = prop.transform;

        packet.Props.Add(new SlimePropsPacket.Prop
        {
            What = kind,
            Position = transform.position,
            Rotation = transform.rotation,
            Scale = transform.localScale,
            TargetId = targetActor ? targetActor!.ActorId.Value : 0
        });
    }

    private void WatchForRoar()
    {
        if (!roarSource) return;

        var cooldown = roarSource!._nextPossibleExplode;
        var roared = cooldown > lastRoarCooldown + 1d && (int)roarSource._state != 0;

        lastRoarCooldown = cooldown;

        if (roared && ActorId.Value != 0)
            Main.SendToAllOrServer(new SlimeBurstPacket { ActorId = ActorId, What = SlimeBurstPacket.Kind.Roar });
    }

    [HideFromIl2Cpp]
    internal void ShowProps(SlimePropsPacket packet)
    {
        if (LocallyOwned || IsDestroyed) return;

        FindPropSources();

        shownProps ??= new Dictionary<Kind, GameObject>();
        propTargets ??= new Dictionary<Kind, long>();
        propsHeardAt = UnityEngine.Time.unscaledTime;

        foreach (var kind in shownProps.Keys.Where(kind => packet.Props.All(prop => prop.What != kind)).ToList())
            RemoveProp(kind);

        foreach (var prop in packet.Props)
        {
            if (!shownProps.TryGetValue(prop.What, out var shown) || !shown)
            {
                var prefab = PrefabOf(prop.What);

                if (!prefab) continue;

                shown = Object.Instantiate(prefab!, prop.Position, prop.Rotation);
                CreateVisualProp(shown);
                shownProps[prop.What] = shown;
            }

            shown.transform.position = prop.Position;
            shown.transform.rotation = prop.Rotation;
            shown.transform.localScale = prop.Scale;
            propTargets[prop.What] = prop.TargetId;
        }
    }

    [HideFromIl2Cpp]
    private GameObject? PrefabOf(Kind kind) => kind switch
    {
        Kind.Vine => vineSource ? vineSource!._vinePrefab : null,
        Kind.Tentacle => tentacleSource ? tentacleSource!.TentaclePrefab : null,
        Kind.GrowthTentacle => growthTentacleSource ? growthTentacleSource!.TentaclePrefab : null,
        Kind.PortalIn => portalSource && portalSource!._createPortalsConfig ? portalSource._createPortalsConfig.InPortalPrefab : null,
        Kind.PortalOut => portalSource && portalSource!._createPortalsConfig ? portalSource._createPortalsConfig.OutPortalPrefab : null,
        _ => null
    };

    private static void CreateVisualProp(GameObject prop)
    {
        foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        foreach (var joint in prop.GetComponentsInChildren<Joint>(true))
            Object.Destroy(joint);

        foreach (var body in prop.GetComponentsInChildren<Rigidbody>(true))
            body.isKinematic = true;

        foreach (var hook in prop.GetComponentsInChildren<TentacleHook>(true))
            hook.enabled = false;

        foreach (var portal in prop.GetComponentsInChildren<Il2CppMonomiPark.SlimeRancher.Slime.Portal.Portal>(true))
            portal.enabled = false;
    }

    private void UpdateShownProps()
    {
        if (shownProps == null || shownProps.Count == 0) return;

        if (UnityEngine.Time.unscaledTime - propsHeardAt > PropTimeoutSeconds)
        {
            ClearShownProps();
            return;
        }

        foreach (var (kind, prop) in shownProps)
        {
            if (kind is not (Kind.Tentacle or Kind.GrowthTentacle) || !prop) continue;

            Stretch(prop, propTargets!.TryGetValue(kind, out var id) ? id : 0);
        }
    }

    private void Stretch(GameObject tentacle, long targetId)
    {
        var hook = tentacle.GetComponentInChildren<TentacleHook>(true);

        if (!hook || !hook.ParentEnd || !hook.HookEnd) return;

        hook.ParentEnd.transform.position = transform.position;

        if (targetId != 0 && ActorManager.Actors.TryGetValue(targetId, out var model))
        {
            var target = model.GetGameObject();

            if (target) hook.HookEnd.transform.position = target.transform.position;
        }

        hook.AdjustConnector();
    }

    [HideFromIl2Cpp]
    private void RemoveProp(Kind kind)
    {
        if (shownProps == null || !shownProps.Remove(kind, out var prop) || !prop) return;

        Object.Destroy(prop);
    }

    private void ClearShownProps()
    {
        if (shownProps == null || shownProps.Count == 0) return;

        foreach (var kind in shownProps.Keys.ToList())
            RemoveProp(kind);
    }
}