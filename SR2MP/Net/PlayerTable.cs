namespace SR2MP.Net;

/// <summary>
/// One player in the session, as the host knows them
/// </summary>
internal sealed class PlayerEntry
{
    /// <summary>
    /// A small number that stands for the player on the wire
    /// </summary>
    /// <remarks> The host is always slot 0 </remarks>
    internal ushort Slot;

    /// <summary>
    /// Counts how many players have held this slot, so a late packet isn't taken for the next player's
    /// </summary>
    internal int Generation;

    internal string PlayerId = string.Empty;
    internal string Username = string.Empty;

    /// <summary>
    /// Whether the online service vouched for the id, as opposed to the host having made it up
    /// </summary>
    internal bool Verified;

    internal PlayerEntry Copy() => (PlayerEntry) MemberwiseClone();
}

internal enum PlayerChangeKind
{
    Joined,
    Left,
    Renamed
}

/// <summary>
/// What changed between two states of the table
/// </summary>
/// <param name="Kind"> What happened </param>
/// <param name="Entry"> The player, as they are after a join or rename and as they were before a leave </param>
/// <param name="OldUsername"> For a rename, what they were called before </param>
internal readonly record struct PlayerChange(PlayerChangeKind Kind, PlayerEntry Entry, string? OldUsername = null);

/// <summary>
/// The list of who is in the session
/// </summary>
internal sealed class PlayerTable
{
    /// <summary>
    /// How long a slot stays unused after its player leaves
    /// </summary>
    internal const double ReuseDelaySeconds = 10;

    internal const ushort HostSlot = 0;

    private readonly Dictionary<ushort, PlayerEntry> bySlot = new();
    private readonly Dictionary<string, PlayerEntry> byId = new(StringComparer.Ordinal);
    private readonly Dictionary<ushort, double> freedAt = new();

    private int lastGeneration;

    // Replaceable for testing & simulation purposes
    
    /// <summary>
    /// The time in seconds
    /// </summary>
    internal Func<double> Clock { get; set; } = () => Environment.TickCount64 / 1000.0;

    internal int Count => bySlot.Count;

    internal IEnumerable<PlayerEntry> All => bySlot.Values;

    /// <summary>
    /// Puts the host in slot 0.
    /// </summary>
    internal PlayerEntry SetHost(string playerId, string username)
    {
        Clear();

        return Place(HostSlot, playerId, username, true);
    }

    /// <summary>
    /// Adds a player
    /// </summary>
    /// <remarks> Increases the generation </remarks>
    internal List<PlayerChange> Join(string playerId, string username, bool verified)
    {
        var changes = new List<PlayerChange>();

        if (byId.TryGetValue(playerId, out var existing))
        {
            changes.Add(new PlayerChange(PlayerChangeKind.Left, existing.Copy()));

            var replaced = Place(existing.Slot, playerId, username, verified);

            changes.Add(new PlayerChange(PlayerChangeKind.Joined, replaced.Copy()));

            return changes;
        }

        var entry = Place(FreeSlot(), playerId, username, verified);

        changes.Add(new PlayerChange(PlayerChangeKind.Joined, entry.Copy()));

        return changes;
    }

    internal PlayerChange? Leave(string playerId)
    {
        if (!byId.TryGetValue(playerId, out var entry) || entry.Slot == HostSlot) return null;

        bySlot.Remove(entry.Slot);
        byId.Remove(playerId);
        freedAt[entry.Slot] = Clock();

        return new PlayerChange(PlayerChangeKind.Left, entry.Copy());
    }

    internal PlayerChange? Rename(string playerId, string username)
    {
        if (!byId.TryGetValue(playerId, out var entry) || entry.Username == username) return null;

        var old = entry.Username;

        entry.Username = username;

        return new PlayerChange(PlayerChangeKind.Renamed, entry.Copy(), old);
    }

    private PlayerEntry Place(ushort slot, string playerId, string username, bool verified)
    {
        if (bySlot.TryGetValue(slot, out var previous))
            byId.Remove(previous.PlayerId);

        var entry = new PlayerEntry
        {
            Slot = slot,
            Generation = ++lastGeneration,
            PlayerId = playerId,
            Username = username,
            Verified = verified
        };

        bySlot[slot] = entry;
        byId[playerId] = entry;
        freedAt.Remove(slot);

        return entry;
    }

    private ushort FreeSlot()
    {
        var now = Clock();

        for (ushort slot = 1; slot < ushort.MaxValue; slot++)
        {
            if (bySlot.ContainsKey(slot)) continue;

            if (freedAt.TryGetValue(slot, out var when) && now - when < ReuseDelaySeconds) continue;

            return slot;
        }

        throw new InvalidOperationException("There is no free player slot.");
    }

    /// <summary>
    /// Applies the new table
    /// </summary>
    /// <returns> Who left, who joined and who was renamed, in that order </returns>
    internal List<PlayerChange> Apply(IReadOnlyList<PlayerEntry> snapshot)
    {
        var changes = new List<PlayerChange>();
        var incoming = snapshot.ToDictionary(e => e.Slot);

        foreach (var old in bySlot.Values.OrderBy(e => e.Slot))
        {
            if (!incoming.TryGetValue(old.Slot, out var now) || now.Generation != old.Generation || now.PlayerId != old.PlayerId)
                changes.Add(new PlayerChange(PlayerChangeKind.Left, old.Copy()));
        }

        foreach (var now in snapshot.OrderBy(e => e.Slot))
        {
            if (!bySlot.TryGetValue(now.Slot, out var old) || old.Generation != now.Generation || old.PlayerId != now.PlayerId)
                changes.Add(new PlayerChange(PlayerChangeKind.Joined, now.Copy()));
            else if (old.Username != now.Username)
                changes.Add(new PlayerChange(PlayerChangeKind.Renamed, now.Copy(), old.Username));
        }

        bySlot.Clear();
        byId.Clear();

        foreach (var entry in snapshot)
        {
            var copy = entry.Copy();

            bySlot[copy.Slot] = copy;
            byId[copy.PlayerId] = copy;
        }

        return changes;
    }

    internal PlayerEntry[] Snapshot() => bySlot.Values.OrderBy(e => e.Slot).Select(e => e.Copy()).ToArray();

    internal string? IdOf(ushort slot) => bySlot.TryGetValue(slot, out var entry) ? entry.PlayerId : null;

    internal ushort? SlotOf(string playerId) => byId.TryGetValue(playerId, out var entry) ? entry.Slot : null;

    internal PlayerEntry? Find(string playerId) => byId.TryGetValue(playerId, out var entry) ? entry : null;

    /// <summary>
    /// Whether a slot still holds the player it held when a packet was made
    /// </summary>
    internal bool IsCurrent(ushort slot, int generation) => bySlot.TryGetValue(slot, out var entry) && entry.Generation == generation;

    internal void Clear()
    {
        bySlot.Clear();
        byId.Clear();
        freedAt.Clear();
    }
}