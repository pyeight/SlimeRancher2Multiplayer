using Il2CppInterop.Runtime;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Regions;

namespace SR2MP.Shared.Managers;

/// <summary>
/// Handles ranch cells, so re-entering areas after a long time doesnt simulate stuff it should not
/// </summary>
internal static class NetworkRanchManager
{
    private const float WakeMargin = 100f;

    private static readonly HashSet<int> RanchGroups = new();
    private static readonly List<RanchCellFastForwarder> LoadedCells = new();
    private static int loadedGroup = -1;

    internal static void Tick()
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (!GameStateLoaded || NetworkZoneManager.Rebuilding) return;

        var current = SystemContext.Instance?.SceneLoader?.CurrentSceneGroup;
        var group = current != null ? NetworkSceneManager.PersistentIdOf(current) : -1;

        if (group < 0) return;

        FindLoadedCells(group);

        var now = GameState.world.worldTime;

        if (LoadedCells.Count > 0)
        {
            RanchGroups.Add(group);

            foreach (var cell in LoadedCells)
            {
                if (cell && OtherPlayerNear(cell._region, group))
                    MoveUp(cell._model, now);
            }

            return;
        }

        if (!OtherPlayerAtRanch()) return;

        foreach (var cell in GameState.GetRanchModel()._ranchCells)
            MoveUp(cell.Value, now);
    }

    private static void FindLoadedCells(int group)
    {
        if (group == loadedGroup && LoadedCells.TrueForAll(cell => cell)) return;

        loadedGroup = group;
        LoadedCells.Clear();
        LoadedCells.AddRange(Object.FindObjectsOfType<RanchCellFastForwarder>());
    }

    private static readonly int HibernationTime = (int)IL2CPP.il2cpp_field_get_offset(
        IL2CPP.GetIl2CppField(Il2CppClassPointerStore<RanchCellModel>.NativeClassPtr, "hibernationTime"));

    private static unsafe void MoveUp(RanchCellModel? cell, double now)
    {
        if (cell == null) return;

        var slept = (byte*)(cell.Pointer + HibernationTime);

        if (*slept != 0) *(double*)(slept + sizeof(double)) = now;
    }

    private static bool OtherPlayerNear(Region? region, int group)
    {
        if (!region) return false;

        var bounds = region!.Bounds;
        bounds.Expand(WakeMargin * 2);

        foreach (var player in OtherLivePlayers())
        {
            if (player.SceneGroup == group && PlayerObjects.TryGetValue(player.PlayerId, out var body) && body
                && bounds.Contains(body.transform.position))
                return true;
        }

        return false;
    }

    private static bool OtherPlayerAtRanch()
    {
        foreach (var player in OtherLivePlayers())
        {
            if (RanchGroups.Contains(player.SceneGroup)) return true;
        }

        return false;
    }

    private static IEnumerable<Client.Models.RemotePlayer> OtherLivePlayers()
        => PlayerManager.GetAllPlayers().Where(player => player.PlayerId != LocalID);
}