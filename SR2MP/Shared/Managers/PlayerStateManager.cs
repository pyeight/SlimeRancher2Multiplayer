using System.Net;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using SR2MP.Packets.Player;
using SR2MP.Shared.Utils;
using SR2MP.Shared.Session;
using Starlight.Storage;

namespace SR2MP.Shared.Managers;

/// <summary>
/// What the host remembers of each player
/// </summary>
internal static partial class PlayerStateManager
{
    private static readonly Dictionary<string, PlayerData> Stored = new(StringComparer.Ordinal);

    /// <summary>
    /// Every player the world remembers, offline ones too, by player id
    /// </summary>
    internal static IReadOnlyDictionary<string, PlayerData> Players => Stored;

    internal static bool HasStoredPlayers => Stored.Count > 0;

    /// <summary>
    /// Reads everything about the local player that the host keeps for them
    /// </summary>
    internal static PlayerStatePacket Capture()
    {
        var packet = new PlayerStatePacket { PlayerId = LocalID };

        try
        {
            var state = SceneContext.Instance?.PlayerState;

            if (state == null) return packet;

            packet.Health = state._model.currHealth;
            packet.Energy = state._model.CurrentEnergy;
            packet.SelectedSlot = state.Ammo?._selectedAmmoIdx ?? 0;
            packet.UnlockedSlots = CaptureUnlockedSlots();
            packet.Inventory = CaptureInventory();
            packet.VacPalette = NetworkPaletteManager.LocalVacPaletteId();

            var player = SceneContext.Instance!.Player;
            var sceneGroup = SystemContext.Instance?.SceneLoader?._currentSceneGroup;

            if (player != null && sceneGroup != null)
            {
                packet.Included |= PlayerStatePacket.Parts.Position;
                packet.Position = player.transform.position;
                packet.Rotation = player.transform.rotation;
                packet.SceneGroup = NetworkSceneManager.PersistentIdOf(sceneGroup);
            }

            if (SessionSettings.SeparateUpgrades)
            {
                packet.Included |= PlayerStatePacket.Parts.Upgrades;
                packet.Upgrades = CaptureUpgrades(state._model.upgradeModel);
            }
            else
            {
                packet.Included |= PlayerStatePacket.Parts.Components;
                packet.Components = CaptureComponents();
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"PlayerState: could not read the local player: {ex.Message}");
        }

        return packet;
    }

    /// <summary>
    /// Changes whenever something in the local vacpack does
    /// </summary>
    internal static string InventorySignature()
    {
        var text = new System.Text.StringBuilder().Append(CaptureUnlockedSlots());

        foreach (var slot in CaptureInventory())
            text.Append('|').Append(slot.SlotIndex).Append(':').Append(slot.Identifiable).Append('x').Append(slot.Count).Append(slot.Radiant ? 'r' : ' ');

        return text.ToString();
    }

    private static int CaptureUnlockedSlots()
    {
        var ammo = SceneContext.Instance?.PlayerState?.Ammo;
        var mask = 0;

        if (ammo?.Slots == null) return mask;

        for (var i = 0; i < ammo.Slots.Count; i++)
            if (InventoryEUtil.GetIsSlotUnlocked(i))
                mask |= 1 << i;

        return mask;
    }

    private static List<NetworkPlayerSlot> CaptureInventory()
    {
        var slots = new List<NetworkPlayerSlot>();
        var ammo = SceneContext.Instance?.PlayerState?.Ammo;

        if (ammo?.Slots == null) return slots;

        for (var i = 0; i < ammo.Slots.Count; i++)
        {
            var slot = ammo.Slots[i];

            if (slot == null || slot.Id == null || slot.Count <= 0) continue;

            var info = InventoryEUtil.GetStarlightSlotInfo(i);

            slots.Add(new NetworkPlayerSlot
            {
                SlotIndex = i,
                Identifiable = NetworkActorManager.GetPersistentID(slot.Id),
                Count = slot.Count,
                Radiant = info?.IsRadiant ?? false
            });
        }

        return slots;
    }

    private static Dictionary<string, int> CaptureComponents()
    {
        var owned = new Dictionary<string, int>();

        foreach (var item in GameState.PlayerModel.UpgradeComponentsModel._ownedComponents)
            owned[item.Key._referenceId] = item.Value;

        return owned;
    }

    private static Dictionary<int, int> CaptureUpgrades(UpgradeModel model)
    {
        var levels = new Dictionary<int, int>();

        foreach (var upgrade in GameContext.Instance.LookupDirector._upgradeDefinitions.items._items)
            if (upgrade != null)
                levels[upgrade.UniqueId] = model.GetUpgradeLevel(upgrade);

        return levels;
    }

    /// <summary>
    /// Applies the stored state back onto the player
    /// </summary>
    internal static void Apply(PlayerStatePacket packet)
    {
        var state = SceneContext.Instance?.PlayerState;

        if (state == null) return;

        HandlingPacket = true;

        try
        {
            ApplyInventory(packet.Inventory, packet.InventoryOnly ? -1 : packet.SelectedSlot);

            if (packet.InventoryOnly) return;

            ApplyVitals(state, packet);
            ApplyPalette(packet.VacPalette);

            if (packet.HasUpgrades && SessionSettings.SeparateUpgrades)
                ApplyUpgrades(state._model.upgradeModel, packet.Upgrades);

            if (packet.HasComponents && !SessionSettings.SeparateUpgrades)
                ApplyComponents(packet.Components);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"PlayerState: could not restore the player: {ex}");
        }
        finally
        {
            HandlingPacket = false;
        }

        if (packet.HasPosition && !packet.InventoryOnly)
            Warp(packet.Position, packet.Rotation, SceneGroupReference(packet.SceneGroup));
    }

    private static void Warp(Vector3 position, Quaternion rotation, string sceneGroup)
    {
        if (string.IsNullOrEmpty(sceneGroup)) return;

        try
        {
            var error = new Warp(sceneGroup, position, rotation).WarpPlayerThere();

            if (error != Starlight.Enums.StarlightError.NoError)
                SrLogger.LogWarning($"PlayerState: could not put the player back in {sceneGroup}: {error}");
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"PlayerState: placing the player failed: {ex}");
        }
    }

    /// <summary>
    /// Empties the inventory
    /// </summary>
    internal static void EmptyInventory()
    {
        var ammo = SceneContext.Instance?.PlayerState?.Ammo;

        if (ammo?.Slots == null) return;

        HandlingPacket = true;

        try
        {
            for (var i = 0; i < ammo.Slots.Count; i++)
            {
                if (InventoryEUtil.GetIsSlotUnlocked(i))
                    InventoryEUtil.ClearSlot(i);
            }
        }
        finally
        {
            HandlingPacket = false;
        }
    }

    private static void ApplyInventory(List<NetworkPlayerSlot> slots, int selected)
    {
        var ammo = SceneContext.Instance.PlayerState.Ammo;

        if (ammo?.Slots == null) return;

        var wanted = new Dictionary<int, NetworkPlayerSlot>();

        foreach (var slot in slots)
            wanted[slot.SlotIndex] = slot;

        for (var i = 0; i < ammo.Slots.Count; i++)
        {
            if (!InventoryEUtil.GetIsSlotUnlocked(i)) continue;

            if (!wanted.TryGetValue(i, out var want))
            {
                InventoryEUtil.ClearSlot(i);
                continue;
            }

            if (!ActorManager.ActorTypes.TryGetValue(want.Identifiable, out var type) || type == null)
            {
                SrLogger.LogWarning($"PlayerState: slot {i} names an unknown type ({want.Identifiable}); it is left empty.");
                InventoryEUtil.ClearSlot(i);
                continue;
            }

            InventoryEUtil.SetStarlightSlotInfo(i, new StarlightSlotItemInfo
            {
                IdentifiableType = type,
                Count = want.Count,
                IsRadiant = want.Radiant
            });
        }

        if (selected >= 0 && selected < ammo.Slots.Count)
            ammo.SetSelectedSlot(selected);
    }

    private static void ApplyVitals(PlayerState state, PlayerStatePacket packet)
    {
        if (packet.Health > 0f)
            state._model.SetHealth(Math.Min(packet.Health, state._model.maxHealth));

        if (packet.Energy > 0f)
            state._model.SetEnergy(packet.Energy);
    }

    private static void ApplyPalette(string paletteId)
    {
        var director = NetworkPaletteManager.Director;
        var target = NetworkPaletteManager.VacTarget;

        if (director == null || target == null) return;

        var palette = string.IsNullOrEmpty(paletteId) ? target.DefaultPalette : NetworkPaletteManager.FindPalette(paletteId);

        if (palette == null || !director.IsOwned(palette)) return;

        director.SetPalette(target, palette);
    }

    private static void ApplyComponents(Dictionary<string, int> owned)
    {
        var model = GameState.PlayerModel.UpgradeComponentsModel;

        foreach (var component in model._upgradeComponentList.items._items)
        {
            if (component == null || !owned.TryGetValue(component._referenceId, out var count)) continue;

            model._ownedComponents[component] = count;
            model.OwnedComponentsChanged?.Invoke(component, count);
        }

        model.NotifyParticipants();
    }

    private static void ApplyUpgrades(UpgradeModel model, Dictionary<int, int> levels)
    {
        var definitions = GameContext.Instance.LookupDirector._upgradeDefinitions.items._items;

        foreach (var definition in definitions)
            if (definition != null && levels.TryGetValue(definition.UniqueId, out var level))
                model.SetUpgradeLevel(definition, level);
    }

    /// <summary>
    /// Sends the local player's state to the host
    /// </summary>
    internal static void SyncLocal()
    {
        if (Main.Server.IsRunning || !Main.Client.IsConnected) return;

        Main.Client.SendPacket(Capture());
    }

    /// <summary>
    /// Whether the host has a record of this player's components
    /// </summary>
    internal static bool HasStoredComponents(string playerId)
        => Entry(playerId).HasComponents;

    /// <summary>
    /// Sends the joining player's last captured state to them
    /// </summary>
    internal static void SendStoredTo(string playerId, IPEndPoint? endPoint)
    {
        if (endPoint == null || !Stored.TryGetValue(playerId, out var stored)) return;

        try
        {
            var packet = ToPacket(playerId, stored);
            var lost = stored.Inventory.Count - packet.Inventory.Count;

            Main.Server.SendToClient(packet, endPoint);

            var lines = new List<string> { "Welcome back, your last state in this world was restored" };

            if (lost > 0)
                lines.Add($"{lost} vacpack slot(s) held things this world no longer has and could not be restored");

            Tell(playerId, endPoint, lines);
            SendChanges(playerId, stored, endPoint, true);

            SrLogger.LogMessage($"Sent the stored state of {playerId} back to them");
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not restore {playerId}: {ex.Message}");
        }
    }

    /// <summary>
    /// Files away what a guest just reported
    /// </summary>
    internal static void Store(PlayerStatePacket packet)
    {
        if (string.IsNullOrEmpty(packet.PlayerId) || packet.Restore || packet.PlayerId == LocalID) return;

        var stored = Entry(packet.PlayerId);
        var before = Describe(stored);

        stored.LastSeen = DateTime.UtcNow.Ticks;

        var username = PlayerManager.GetPlayer(packet.PlayerId)?.Username;

        if (!string.IsNullOrEmpty(username)) stored.Username = username;

        stored.Health = packet.Health;
        stored.Energy = packet.Energy;
        stored.SelectedSlot = packet.SelectedSlot;
        stored.UnlockedSlots = packet.UnlockedSlots;
        stored.VacPalette = packet.VacPalette;
        stored.Inventory = ToStored(packet.Inventory);

        if (before != Describe(stored))
            Components.UI.Native.MultiplayerMenu.InventoriesChanged();

        stored.HasPosition = packet.HasPosition;

        if (packet.HasPosition)
        {
            stored.Position = packet.Position;
            stored.Rotation = packet.Rotation;
            stored.SceneGroup = SceneGroupReference(packet.SceneGroup);
        }

        stored.HasUpgrades = packet.HasUpgrades;

        if (packet.HasUpgrades)
            stored.Upgrades = new Dictionary<int, int>(packet.Upgrades);

        stored.HasComponents = packet.HasComponents;

        if (packet.HasComponents)
            stored.Components = packet.Components.Select(x => new StoredComponent { ReferenceId = x.Key, Count = x.Value }).ToList();
    }

    private static string Describe(PlayerData stored)
        => stored.UnlockedSlots + string.Join('|', stored.Inventory.Select(slot => $"{slot.SlotIndex}:{slot.ReferenceId}x{slot.Count}{slot.Radiant}"));

    private static PlayerStatePacket ToPacket(string playerId, PlayerData stored)
    {
        var packet = new PlayerStatePacket
        {
            PlayerId = playerId,
            Included = PlayerStatePacket.Parts.Restore,
            Health = stored.Health,
            Energy = stored.Energy,
            SelectedSlot = stored.SelectedSlot,
            VacPalette = stored.VacPalette,
            Inventory = ToWire(stored.Inventory)
        };

        var sceneGroup = SceneGroupId(stored.SceneGroup);

        if (stored.HasPosition && sceneGroup >= 0)
        {
            packet.Included |= PlayerStatePacket.Parts.Position;
            packet.Position = stored.Position;
            packet.Rotation = stored.Rotation;
            packet.SceneGroup = sceneGroup;
        }

        if (stored.HasUpgrades && SessionSettings.SeparateUpgrades)
        {
            packet.Included |= PlayerStatePacket.Parts.Upgrades;
            packet.Upgrades = new Dictionary<int, int>(stored.Upgrades);
        }

        if (stored.HasComponents && !SessionSettings.SeparateUpgrades)
        {
            packet.Included |= PlayerStatePacket.Parts.Components;
            packet.Components = stored.Components.ToDictionary(x => x.ReferenceId, x => x.Count);
        }

        return packet;
    }

    private static PlayerData Entry(string playerId)
    {
        if (!Stored.TryGetValue(playerId, out var stored))
            Stored[playerId] = stored = new PlayerData();

        return stored;
    }

    private static List<StoredInventorySlot> ToStored(List<NetworkPlayerSlot> slots)
    {
        var converted = new List<StoredInventorySlot>(slots.Count);

        foreach (var slot in slots)
        {
            var referenceId = ReferenceIdOf(slot.Identifiable);

            if (referenceId == null) continue;

            converted.Add(new StoredInventorySlot
            {
                SlotIndex = slot.SlotIndex,
                ReferenceId = referenceId,
                Count = slot.Count,
                Radiant = slot.Radiant
            });
        }

        return converted;
    }

    private static List<NetworkPlayerSlot> ToWire(List<StoredInventorySlot> slots)
    {
        var converted = new List<NetworkPlayerSlot>(slots.Count);

        foreach (var slot in slots)
        {
            var type = FindType(slot.ReferenceId);

            if (type == null)
            {
                SrLogger.LogWarning($"PlayerState: '{slot.ReferenceId}' is not in this world, so that slot is not sent back");
                continue;
            }

            converted.Add(new NetworkPlayerSlot
            {
                SlotIndex = slot.SlotIndex,
                Identifiable = NetworkActorManager.GetPersistentID(type),
                Count = slot.Count,
                Radiant = slot.Radiant
            });
        }

        return converted;
    }

    private static string? ReferenceIdOf(int persistentId)
    {
        if (!ActorManager.ActorTypes.TryGetValue(persistentId, out var type) || type == null) return null;

        return string.IsNullOrEmpty(type.ReferenceId) ? null : type.ReferenceId;
    }

    /// <summary>
    /// The identifiable type with this reference id, or null when this world has none
    /// </summary>
    internal static IdentifiableType? FindType(string referenceId)
    {
        foreach (var type in ActorManager.ActorTypes.Values)
            if (type != null && string.Equals(type.ReferenceId, referenceId, StringComparison.Ordinal))
                return type;

        return null;
    }

    private static string SceneGroupReference(int persistentId)
    {
        try
        {
            return NetworkSceneManager.GetSceneGroup(persistentId)?.ReferenceId ?? string.Empty;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static int SceneGroupId(string referenceId)
    {
        if (string.IsNullOrEmpty(referenceId)) return -1;

        foreach (var (id, sceneGroup) in NetworkSceneManager.GetAllSceneGroups())
            if (sceneGroup != null && string.Equals(sceneGroup.ReferenceId, referenceId, StringComparison.Ordinal))
                return id;

        return -1;
    }

    /// <summary>
    /// Takes the stored players out of a save that has just been loaded
    /// </summary>
    internal static void LoadFrom(MultiplayerSaveData save)
    {
        Forget();

        if (save.Players == null) return;

        foreach (var (playerId, stored) in save.Players)
            if (!string.IsNullOrEmpty(playerId) && stored != null)
                Stored[playerId] = stored;

        SrLogger.LogMessage($"PlayerState: this world remembers {Stored.Count} player(s)");
    }

    /// <summary>
    /// Puts the stored players into the save being written
    /// </summary>
    internal static void WriteInto(MultiplayerSaveData save)
        => save.Players = new Dictionary<string, PlayerData>(Stored, StringComparer.Ordinal);

    /// <summary>
    /// Drops everything, for a save that has none or a session that has ended
    /// </summary>
    internal static void Forget() => Stored.Clear();
}