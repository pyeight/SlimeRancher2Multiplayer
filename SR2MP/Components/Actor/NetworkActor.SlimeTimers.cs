using System.Reflection;
using System.Text.RegularExpressions;
using SR2MP.Packets.Actor;

namespace SR2MP.Components.Actor;

internal sealed partial class NetworkActor
{
    /// <summary>
    /// Handles timestamps for slime AI
    /// </summary>
    private static class SlimeTimers
    {
        private const byte RealClock = 0;
        private const byte WorldClock = 1;
        private const byte PlainValue = 2;
        private const string DelayName = "_nextExplodeDelayTime";

        private const double Plausible = 50000d;

        private static readonly Regex TimerName = new("^_(\\w*Time|nextPossibleExplode)$", RegexOptions.Compiled);

        private static readonly Dictionary<Type, PropertyInfo[]> Fields = new();

        private static PropertyInfo[] FieldsOf(Type type)
        {
            if (Fields.TryGetValue(type, out var known)) return known;

            known = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(property => property.CanRead && property.CanWrite
                    && (property.PropertyType == typeof(double) && TimerName.IsMatch(property.Name)
                        || property.PropertyType == typeof(float) && property.Name == DelayName))
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .ToArray();

            Fields[type] = known;

            return known;
        }

        private static double Clock(byte kind)
            => kind == WorldClock
                ? SceneContext.Instance?.TimeDirector?.WorldTime() ?? 0d
                : UnityEngine.Time.timeAsDouble;

        internal static List<SlimeTimersPacket.Timer> Capture(SubbehaviourPlexer? plexer, Subbehaviour[] behaviours)
        {
            var timers = new List<SlimeTimersPacket.Timer>();

            if (plexer != null)
                CaptureFrom(plexer, -1, timers);

            for (var i = 0; i < behaviours.Length && i < sbyte.MaxValue; i++)
                if (behaviours[i] != null)
                    CaptureFrom(behaviours[i], i, timers);

            return timers;
        }

        private static void CaptureFrom(object component, int behaviour, List<SlimeTimersPacket.Timer> into)
        {
            var fields = FieldsOf(component.GetType());
            var real = Clock(RealClock);
            var world = Clock(WorldClock);

            for (var i = 0; i < fields.Length && i < byte.MaxValue; i++)
            {
                if (fields[i].PropertyType == typeof(float))
                {
                    float plain;

                    try { plain = (float)(fields[i].GetValue(component) ?? 0f); }
                    catch (Exception) { continue; }

                    if (plain <= 0f) continue;

                    into.Add(new SlimeTimersPacket.Timer
                    {
                        Behaviour = (sbyte)behaviour,
                        Field = (byte)i,
                        Clock = PlainValue,
                        Remaining = plain
                    });

                    continue;
                }

                double value;

                try { value = (double)(fields[i].GetValue(component) ?? 0d); }
                catch (Exception) { continue; }

                if (value == 0d) continue;

                var nearReal = Math.Abs(value - real);
                var nearWorld = Math.Abs(value - world);
                var clock = nearWorld < nearReal ? WorldClock : RealClock;
                var left = value - (clock == WorldClock ? world : real);

                if (Math.Abs(left) > Plausible || left <= 0d) continue;

                into.Add(new SlimeTimersPacket.Timer
                {
                    Behaviour = (sbyte)behaviour,
                    Field = (byte)i,
                    Clock = clock,
                    Remaining = (float)left
                });
            }
        }

        internal static void Apply(SubbehaviourPlexer plexer, Subbehaviour[] behaviours, List<SlimeTimersPacket.Timer> timers)
        {
            foreach (var timer in timers)
            {
                try
                {
                    object? target = timer.Behaviour < 0
                        ? plexer
                        : timer.Behaviour < behaviours.Length ? behaviours[timer.Behaviour] : null;

                    if (target == null) continue;

                    var fields = FieldsOf(target.GetType());

                    if (timer.Field >= fields.Length) continue;

                    if (timer.Clock == PlainValue)
                        fields[timer.Field].SetValue(target, timer.Remaining);
                    else
                        fields[timer.Field].SetValue(target, Clock(timer.Clock) + timer.Remaining);
                }
                catch (Exception ex)
                {
                    SrLogger.LogDebug($"Could not restore a slime timer: {ex.Message}");
                }
            }
        }
    }
}