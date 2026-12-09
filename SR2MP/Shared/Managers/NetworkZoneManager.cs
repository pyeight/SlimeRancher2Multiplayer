namespace SR2MP.Shared.Managers;

/// <summary>
/// The zone manager, gates specific zone-related stuff
/// </summary>
internal static class NetworkZoneManager
{
    private static readonly List<(Behaviour Component, bool Vanilla)> Gated = new();
    private static bool running = true;
    private static bool rebuilding;

    /// <summary>
    /// Set from a zone starting to load until its actors are rebuilt
    /// </summary>
    internal static bool Rebuilding
    {
        get => rebuilding;
        set
        {
            rebuilding = value;
            Refresh();
        }
    }

    private static bool ShouldRun
        => (!Main.Server.IsRunning && !Main.Client.IsConnected)
           || (!rebuilding && NetworkSceneManager.RunsCurrentSceneGroup());

    internal static void Gate(Behaviour component)
    {
        Gated.Add((component, component.enabled));

        if (!ShouldRun)
            component.enabled = false;
    }

    /// <summary>
    /// Turns the zone's simulation on or off after the players or the zone changed
    /// </summary>
    internal static void Refresh()
    {
        Gated.RemoveAll(entry => !entry.Component);

        var run = ShouldRun;

        if (run == running) return;

        running = run;

        foreach (var (component, vanilla) in Gated)
            component.enabled = run && vanilla;
    }
}