using Il2CppMonomiPark.SlimeRancher.Slime;
using Il2CppMonomiPark.SlimeRancher.Slime.Hyper;
using Il2CppMonomiPark.SlimeRancher.Slime.Portal;
using Il2CppMonomiPark.SlimeRancher.Slime.Tangle;
using SR2MP.Patches.Actor;

namespace SR2MP.Components.Actor;

internal sealed partial class NetworkActor
{
    /// <summary>
    /// The parts of a slime's behavior that are for show
    /// </summary>
    private static class SlimeBehaviourReplay
    {
        private static bool Cosmetic(Subbehaviour? behaviour)
            => behaviour != null
               && (behaviour.TryCast<AweTowardsAttractors>() != null
                   || behaviour.TryCast<AweTowardsLargos>() != null
                   || behaviour.TryCast<FleeThreats>() != null
                   || behaviour.TryCast<RockSlimeRoll>() != null
                   || behaviour.TryCast<SlimeFlee>() != null
                   || behaviour.TryCast<DazeReact>() != null
                   || behaviour.TryCast<BunnyHop>() != null
                   || behaviour.TryCast<SlimeHoverAndDash>() != null);

        /// <summary>
        /// Shows a change from <paramref name="previous"/> to <paramref name="next"/>
        /// </summary>
        internal static void Show(Subbehaviour? previous, Subbehaviour? next, bool changed, byte previousState, byte state)
        {
            var wasHandling = HandlingPacket;
            var wasMuted = OnSlimeAudioPlay.Muted;

            // Sounds have their own packets, faces don't :p
            HandlingPacket = true;
            OnSlimeAudioPlay.Muted = true;

            try
            {
                if (changed)
                {
                    if (Cosmetic(previous)) Try(() => previous!.Deselected());
                    if (Cosmetic(next)) Try(() => next!.Selected());
                }

                var hyper = next?.TryCast<SlimeHoverAndDash>();

                if (hyper != null) ShowHyper(hyper, previousState, state);

                ShowBoom(previous, next, state);
                ShowDazeCharge(previous, next, changed, previousState, state);
            }
            finally
            {
                HandlingPacket = wasHandling;
                OnSlimeAudioPlay.Muted = wasMuted;
            }
        }

        private static void ShowHyper(SlimeHoverAndDash hyper, byte previousState, byte state)
        {
            if (state == previousState) return;

            if (state == (byte)SlimeHoverAndDash.HoverAndDashState.CHARGE) Try(() => hyper.BeginCharge());
            else if (state == (byte)SlimeHoverAndDash.HoverAndDashState.DASHING) Try(() => hyper.BeginDash());

            hyper.DashState = (SlimeHoverAndDash.HoverAndDashState)state;
        }

        private static void ShowDazeCharge(Subbehaviour? previous, Subbehaviour? next, bool changed, byte previousState, byte state)
        {
            var left = previous?.TryCast<DazePeriodically>();

            if (left != null && changed && previousState == 2)
                Try(() => DazeUtil.StopChargeEffect(left.GetChargeFX()));

            var daze = next?.TryCast<DazePeriodically>();

            if (daze == null || (!changed && state == previousState)) return;

            if (state == 2)
                Try(() => DazeUtil.StartChargeEffect(daze.GetChargeFX(), daze._config.ChargeDuration));
            else if (!changed && previousState == 2)
                Try(() => DazeUtil.StopChargeEffect(daze.GetChargeFX()));
        }

        private static void ShowBoom(Subbehaviour? previous, Subbehaviour? next, byte state)
        {
            var left = previous?.TryCast<BoomSlimeExplode>();

            if (left != null && next?.Pointer != previous!.Pointer)
            {
                left._state = 0;
                ShowCharge(left, false);
            }

            var boom = next?.TryCast<BoomSlimeExplode>();

            if (boom == null) return;

            boom._state = (BoomSlimeExplode.State)state;

            if (state == 1 && boom._explosionTime <= UnityEngine.Time.timeAsDouble)
                boom._explosionTime = UnityEngine.Time.timeAsDouble + BoomSlimeExplode.ExplosionPrepTime;

            ShowCharge(boom, state == 1);
        }

        private static void ShowCharge(BoomSlimeExplode boom, bool charging)
        {
            foreach (var marker in boom.GetComponentsInChildren<ExplodeIndicatorMarker>(true))
                Try(() => marker.SetActive(charging));
        }

        /// <summary>
        /// The actor a behavior is going for, if it is one that goes for one
        /// </summary>
        internal static GameObject? TargetOf(Subbehaviour? behaviour)
        {
            if (behaviour == null) return null;

            try
            {
                var goTo = behaviour.TryCast<GotoConsumable>();
                if (goTo != null) return goTo._target;

                var stalk = behaviour.TryCast<StalkConsumable>();
                if (stalk != null) return stalk._target;

                var daze = behaviour.TryCast<DazeAndGotoConsumable>();
                if (daze != null) return daze._target;

                var hunt = behaviour.TryCast<ParkourHunt>();
                if (hunt != null) return hunt._target;

                var hop = behaviour.TryCast<BunnyHop>();
                if (hop != null) return hop._hopTarget;

                var dash = behaviour.TryCast<SlimeHoverAndDash>();
                if (dash != null) return dash._target;

                var portals = behaviour.TryCast<CreatePortals>();
                if (portals != null) return portals._target;

                var vine = behaviour.TryCast<GroundVine>();
                if (vine != null) return vine._target;

                var tentacle = behaviour.TryCast<TentacleGrapple>();
                if (tentacle != null) return tentacle._target;
            }
            catch { /* silence */ }

            return null;
        }

        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                SrLogger.LogDebug($"A slime behaviour could not be shown: {ex.Message}");
            }
        }
    }
}