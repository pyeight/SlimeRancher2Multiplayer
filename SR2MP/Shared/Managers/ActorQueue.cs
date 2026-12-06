namespace SR2MP.Shared.Managers;

/// <summary>
/// Work for an actor that waits until the actor can take it to prevent clashes
/// </summary>
internal static class ActorQueue
{
    private const float Interval = 0.5f;
    private const int PerTick = 12;

    private sealed class Job
    {
        internal long ActorId;
        internal string Name = string.Empty;
        internal Func<bool> Attempt = () => true;
        internal int TriesLeft;
        internal float Due;
    }

    private static readonly List<Job> Jobs = new();

    internal static int Pending => Jobs.Count;

    /// <summary>
    /// Queues work for an actor, the same name replaces the older job
    /// </summary>
    /// <param name="actorId"> The actor </param>
    /// <param name="name"> What the work is </param>
    /// <param name="attempt"> Does the work and says whether it's done, throwing counts as not done </param>
    /// <param name="tries"> How many times to try before giving up </param>
    internal static void Run(long actorId, string name, Func<bool> attempt, int tries = 40)
    {
        Jobs.RemoveAll(job => job.ActorId == actorId && job.Name == name);

        Jobs.Add(new Job
        {
            ActorId = actorId,
            Name = name,
            Attempt = attempt,
            TriesLeft = tries,
            Due = Time.unscaledTime
        });
    }

    internal static void Process()
    {
        if (Jobs.Count == 0) return;

        var now = Time.unscaledTime;
        var ran = 0;

        for (var i = 0; i < Jobs.Count && ran < PerTick; i++)
        {
            var job = Jobs[i];

            if (job.Due > now) continue;

            if (!ActorManager.Actors.ContainsKey(job.ActorId))
            {
                Jobs.RemoveAt(i--);
                continue;
            }

            ran++;

            bool done;

            try
            {
                done = job.Attempt();
            }
            catch (Exception ex)
            {
                SrLogger.LogDebug($"Actor job '{job.Name}' for {job.ActorId} threw: {ex.Message}");
                done = false;
            }

            if (done || --job.TriesLeft <= 0)
            {
                if (!done) SrLogger.LogWarning($"Gave up on '{job.Name}' for actor {job.ActorId}.");

                Jobs.RemoveAt(i--);
                continue;
            }

            job.Due = now + Interval;
        }
    }

    internal static void Clear() => Jobs.Clear();
}