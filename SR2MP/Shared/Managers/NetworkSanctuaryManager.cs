using Il2CppInterop.Runtime;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;
using Il2CppMonomiPark.SlimeRancher.Slime;
using Il2CppMonomiPark.SlimeRancher.UI.Themes;
using SR2MP.Packets.Sanctuary;

namespace SR2MP.Shared.Managers;

/// <summary>
/// The Sanctuary manager, used for radiants, decorations & designs
/// </summary>
internal static partial class NetworkSanctuaryManager
{
    /// <summary>
    /// Whether this machine's spawner is the one that spawns
    /// </summary>
    internal static bool IsSpawnOwner(SceneGroup sanctuary) => NetworkSceneManager.RunsSceneGroup(sanctuary);

    private static RadiantSlimeDirector? radiant;

    internal static RadiantSlimeDirector? RadiantDirector
    {
        get
        {
            if (radiant != null) return radiant;

            radiant = Object.FindObjectOfType(Il2CppType.Of<RadiantSlimeDirector>())?.TryCast<RadiantSlimeDirector>();

            return radiant;
        }
    }

    internal static DecoSpawnerStatePacket? CaptureDeco()
    {
        var model = GameState?.GetDecoSpawnerModel();

        if (model == null) return null;

        var packet = new DecoSpawnerStatePacket
        {
            NextSpawnTime = model.NextDecoSpawnTime,
            ExpireTime    = model.CurrDecoExpireTime,
            CurrentDeco   = model.CurrDecoSpawned == null ? -1 : NetworkActorManager.GetPersistentID(model.CurrDecoSpawned),
            FirstTime     = model.IsFirstTimeSpawning
        };

        if (model.DecosSpawnedThisRound != null)
        {
            for (var i = 0; i < model.DecosSpawnedThisRound.Count; i++)
            {
                var deco = model.DecosSpawnedThisRound[i];

                if (deco != null) packet.SpawnedThisRound.Add(NetworkActorManager.GetPersistentID(deco));
            }
        }

        return packet;
    }

    internal static void ApplyDeco(DecoSpawnerStatePacket packet)
    {
        var model = GameState?.GetDecoSpawnerModel();

        if (model == null) return;

        model.NextDecoSpawnTime   = packet.NextSpawnTime;
        model.CurrDecoExpireTime  = packet.ExpireTime;
        model.IsFirstTimeSpawning = packet.FirstTime;
        model.CurrDecoSpawned     = packet.CurrentDeco < 0 || !ActorManager.ActorTypes.TryGetValue(packet.CurrentDeco, out var current) ? null : current?.TryCast<GadgetDefinition>();

        if (model.DecosSpawnedThisRound != null)
        {
            model.DecosSpawnedThisRound.Clear();

            foreach (var id in packet.SpawnedThisRound)
                if (ActorManager.ActorTypes.TryGetValue(id, out var deco) && deco?.TryCast<GadgetDefinition>() is { } gadget) model.DecosSpawnedThisRound.Add(gadget);
        }
    }

    #region Room styles

    private static Dictionary<string, ThemeDefinition>? themes;

    internal static SanctuaryThemeInventoryModel? Inventory =>
        SceneContext.Instance == null ? null : SceneContext.Instance.PlayerState?._model?.SanctuaryThemeInventory;

    /// <summary>
    /// The style with this reference id
    /// </summary>
    internal static ThemeDefinition? Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (themes != null && themes.TryGetValue(id, out var known) && known != null) return known;

        themes = new Dictionary<string, ThemeDefinition>();

        foreach (var found in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ThemeDefinition>()))
        {
            var theme = found?.TryCast<ThemeDefinition>();

            if (theme != null && !string.IsNullOrEmpty(theme.ReferenceId)) themes[theme.ReferenceId] = theme;
        }

        return themes.TryGetValue(id, out var fresh) ? fresh : null;
    }

    /// <summary>
    /// The room's controller
    /// </summary>
    internal static SanctuaryRoomController? FindRoom(string roomId)
    {
        foreach (var found in Object.FindObjectsOfType(Il2CppType.Of<SanctuaryRoomController>()))
        {
            var room = found?.TryCast<SanctuaryRoomController>();

            if (room != null && room.Id == roomId) return room;
        }

        return null;
    }

    #endregion
}