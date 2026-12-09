using Starlight.Saving;

namespace SR2MP.Shared.Utils;
// TODO: wrong namespace

/// <summary>
/// Everything that is stored in the host's save file
/// </summary>
internal sealed class MultiplayerSaveData : RootSave
{
    [StoreInSave] public Dictionary<string, PlayerData> Players = new();
}

/// <summary>
/// One player as the host last saw them
/// </summary>
internal sealed class PlayerData : SubSave
{
    [StoreInSave] public string Username = string.Empty;

    /// <summary>
    /// When the host last heard from them, as UTC ticks
    /// </summary>
    [StoreInSave] public long LastSeen;

    [StoreInSave] public List<StoredInventorySlot> Inventory = new();
    [StoreInSave] public int SelectedSlot;
    [StoreInSave] public int UnlockedSlots;

    [StoreInSave] public bool HostEdited;
    [StoreInSave] public List<StoredInventorySlot> BeforeHostEdit = new();
    [StoreInSave] public List<StoredInventorySlot> AfterHostEdit = new();
    [StoreInSave] public int DroppedByHost;

    [StoreInSave] public float Health;
    [StoreInSave] public float Energy;

    [StoreInSave] public bool HasPosition;
    [StoreInSave] public Vector3 Position;
    [StoreInSave] public Quaternion Rotation = Quaternion.identity;

    /// <summary>
    /// The scene group they were in, by reference id
    /// </summary>
    [StoreInSave] public string SceneGroup = string.Empty;

    /// <summary>
    /// The reference id of the palette on their vac, empty for the default one
    /// </summary>
    [StoreInSave] public string VacPalette = string.Empty;

    /// <summary>
    /// Their upgrade levels
    /// </summary>
    [StoreInSave] public bool HasUpgrades;
    [StoreInSave] public Dictionary<int, int> Upgrades = new();

    /// <summary>
    /// The upgrade components they have
    /// </summary>
    [StoreInSave] public bool HasComponents;
    [StoreInSave] public List<StoredComponent> Components = new();
}

/// <summary>
/// How many of one upgrade component a player holds
/// </summary>
internal sealed class StoredComponent : SubSave
{
    [StoreInSave] public string ReferenceId = string.Empty;
    [StoreInSave] public int Count;
}

/// <summary>
/// One occupied vacpack slot
/// </summary>
/// <remarks> Reference id and not the persistence id, which moves when a mod adds types </remarks>
internal sealed class StoredInventorySlot : SubSave
{
    [StoreInSave] public int SlotIndex;
    [StoreInSave] public string ReferenceId = string.Empty;
    [StoreInSave] public int Count;
    [StoreInSave] public bool Radiant;
}