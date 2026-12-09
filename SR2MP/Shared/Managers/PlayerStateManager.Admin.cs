using SR2MP.Packets.Player;
using SR2MP.Shared.Utils;
using Starlight.Enums.Features;

namespace SR2MP.Shared.Managers;

/// <summary>
/// What the host can do with the players it remembers
/// </summary>
internal static partial class PlayerStateManager
{
    /// <summary>
    /// The most one drop press can put in the world
    /// </summary>
    private const int DropLimit = 200;

    /// <summary>
    /// Whether this player is connected right now
    /// </summary>
    internal static bool IsOnline(string playerId) => PlayerManager.GetPlayer(playerId) != null;

    /// <summary>
    /// Players the world remembers, online ones first and then by name
    /// </summary>
    internal static List<KeyValuePair<string, PlayerData>> Known()
    {
        var known = new List<KeyValuePair<string, PlayerData>>(Stored);

        known.Sort((a, b) =>
        {
            var online = IsOnline(b.Key).CompareTo(IsOnline(a.Key));

            return online != 0
                ? online
                : string.Compare(NameOf(a.Key, a.Value), NameOf(b.Key, b.Value), StringComparison.OrdinalIgnoreCase);
        });

        return known;
    }

    internal static string NameOf(string playerId, PlayerData stored)
    {
        var live = PlayerManager.GetPlayer(playerId)?.Username;

        if (!string.IsNullOrEmpty(live)) return live;

        return string.IsNullOrEmpty(stored.Username) ? playerId : stored.Username;
    }

    internal static int ItemCount(PlayerData stored)
    {
        var total = 0;

        foreach (var slot in stored.Inventory)
            total += slot.Count;

        return total;
    }

    /// <summary>
    /// What a stored slot is called
    /// </summary>
    internal static string ItemName(StoredInventorySlot slot)
    {
        var type = FindType(slot.ReferenceId);

        return type == null ? slot.ReferenceId : type.GetName(false);
    }

    /// <summary>
    /// Changes how many of a slot's item a player has
    /// </summary>
    internal static void AddToSlot(string playerId, int slotIndex, int delta)
    {
        if (!CheatsEnabled || !Stored.TryGetValue(playerId, out var stored)) return;

        var slot = stored.Inventory.Find(candidate => candidate.SlotIndex == slotIndex);

        if (slot == null) return;

        Remember(stored);

        slot.Count = Math.Max(1, slot.Count + delta);

        Pushed(playerId, stored);
    }

    /// <summary>
    /// The slots a player has
    /// </summary>
    internal static List<int> SlotsOf(PlayerData stored)
    {
        var mask = stored.UnlockedSlots == 0 ? 0b1111 : stored.UnlockedSlots;

        foreach (var slot in stored.Inventory)
            mask |= 1 << slot.SlotIndex;

        var slots = new List<int>();

        for (var i = 0; i < 32; i++)
            if ((mask & (1 << i)) != 0)
                slots.Add(i);

        return slots;
    }

    /// <summary>
    /// What can go into this slot
    /// </summary>
    internal static List<IdentifiableType> AllowedIn(int slotIndex)
    {
        try
        {
            return InventoryEUtil.GetSlotAllowedIdentifiableTypes(slotIndex)
                .Where(type => type != null && type.icon != null && FindType(type.ReferenceId) != null)
                .OrderBy(type => type.GetName(false), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"PlayerState: could not list what can go in slot {slotIndex}: {ex.Message}");
            return new List<IdentifiableType>();
        }
    }

    /// <summary>
    /// Puts an item into a players vac slot
    /// </summary>
    internal static void SetSlot(string playerId, int slotIndex, string referenceId)
    {
        if (!CheatsEnabled || !Stored.TryGetValue(playerId, out var stored)) return;

        Remember(stored);

        var slot = stored.Inventory.Find(candidate => candidate.SlotIndex == slotIndex);

        if (slot == null)
            stored.Inventory.Add(slot = new StoredInventorySlot { SlotIndex = slotIndex, Count = 1 });

        slot.ReferenceId = referenceId;
        slot.Radiant = false;

        Pushed(playerId, stored);
    }

    /// <summary>
    /// Toggles the radiancy of a slime in a players vac slot
    /// </summary>
    internal static void SetRadiant(string playerId, int slotIndex, bool radiant)
    {
        if (!CheatsEnabled || !Stored.TryGetValue(playerId, out var stored)) return;

        var slot = stored.Inventory.Find(candidate => candidate.SlotIndex == slotIndex);

        if (slot == null) return;

        Remember(stored);

        slot.Radiant = radiant;

        Pushed(playerId, stored);
    }

    /// <summary>
    /// Clears a vac slot of a player
    /// </summary>
    internal static void ClearSlot(string playerId, int slotIndex)
    {
        if (!CheatsEnabled || !Stored.TryGetValue(playerId, out var stored)) return;

        Remember(stored);

        stored.Inventory.RemoveAll(slot => slot.SlotIndex == slotIndex);

        Pushed(playerId, stored);
    }

    /// <summary>
    /// Clears an entire inventory of a player
    /// </summary>
    internal static void ClearInventory(string playerId)
    {
        if (!CheatsEnabled || !Stored.TryGetValue(playerId, out var stored)) return;

        Remember(stored);

        stored.Inventory.Clear();

        Pushed(playerId, stored);
    }

    /// <summary>
    /// Drops what an offline player had in their inventory in the world in front of the host
    /// </summary>
    /// <param name="slotIndex"> The one slot to drop, or null for everything </param>
    /// <returns> How many items were dropped into the world </returns>
    internal static int DropIntoWorld(string playerId, int? slotIndex = null)
    {
        if (IsOnline(playerId) || !Stored.TryGetValue(playerId, out var stored)) return 0;

        var player = SceneContext.Instance?.Player;

        if (player == null) return 0;

        var dropped = 0;
        var waiting = new List<(IdentifiableType Type, bool Radiant)>();
        var remaining = new List<StoredInventorySlot>();

        foreach (var slot in stored.Inventory)
        {
            if (slotIndex != null && slot.SlotIndex != slotIndex)
            {
                remaining.Add(slot);
                continue;
            }

            var type = FindType(slot.ReferenceId);

            if (type == null)
            {
                SrLogger.LogWarning($"PlayerState: '{slot.ReferenceId}' is not available in this world");
                remaining.Add(slot);
                continue;
            }

            var count = Math.Min(slot.Count, DropLimit - dropped);

            for (var i = 0; i < count; i++)
                waiting.Add((type, slot.Radiant));

            dropped += count;

            if (slot.Count > count)
            {
                slot.Count -= count;
                remaining.Add(slot);
            }
        }

        stored.Inventory = remaining;
        stored.DroppedByHost += dropped;

        MelonLoader.MelonCoroutines.Start(SpawnInLayers(waiting, player.transform.position, player.transform.forward));

        SrLogger.LogMessage($"Dropped {dropped} item(s) of {NameOf(playerId, stored)} back into the world");

        return dropped;
    }

    private const int DropColumns = 4;
    private const float DropSpacing = 1.4f;

    private static System.Collections.IEnumerator SpawnInLayers(List<(IdentifiableType Type, bool Radiant)> items, Vector3 around, Vector3 forward)
    {
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;

        var right = Vector3.Cross(Vector3.up, forward);
        var centre = around + forward * 5f + Vector3.up * 2f;
        var perLayer = DropColumns * DropColumns;
        var half = (DropColumns - 1) / 2f;

        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0 && i % perLayer == 0)
                yield return new WaitForSeconds(0.8f);

            var column = i % DropColumns - half;
            var row = i % perLayer / DropColumns - half;

            Spawn(items[i].Type, centre + right * (column * DropSpacing) + forward * (row * DropSpacing), items[i].Radiant);
        }
    }

    private static void Spawn(IdentifiableType type, Vector3 position, bool radiant)
    {
        try
        {
            var spawned = type.SpawnActor(position, Quaternion.identity);

            if (radiant && spawned != null && FeatureFlag.SupportRadiant.HasFlag())
                SpawnEUtil.SetAnyRadiantSlimeAppearance(spawned.GetComponent<IdentifiableActor>());
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"PlayerState: could not put {type.ReferenceId} into the world: {ex.Message}");
        }
    }

    private static void Pushed(string playerId, PlayerData stored)
    {
        stored.AfterHostEdit = Copy(stored.Inventory);

        if (!Main.Server.IsRunning || !IsOnline(playerId)) return;

        var client = Main.Server.ClientManager.GetAllClients().FirstOrDefault(known => known.PlayerId == playerId);

        if (client == null) return;

        Main.Server.SendToClient(new PlayerStatePacket
        {
            PlayerId = playerId,
            Included = PlayerStatePacket.Parts.Restore | PlayerStatePacket.Parts.InventoryOnly,
            SelectedSlot = stored.SelectedSlot,
            Inventory = ToWire(stored.Inventory)
        }, client.EndPoint);

        NoticesDue[playerId] = Time.unscaledTime + NoticeQuietSeconds;
    }
}