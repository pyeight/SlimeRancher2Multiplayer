namespace SR2MP.Shared.Managers;

/// <summary>
/// Who owns each actor, drone or garden, and how often it changed hands
/// </summary>
internal sealed class OwnerLedger<TKey> where TKey : notnull
{
    private static readonly OwnerEntry Nobody = new(string.Empty, 0);

    private readonly Dictionary<TKey, OwnerEntry> entries = new();

    internal OwnerEntry this[TKey id] => entries.TryGetValue(id, out var entry) ? entry : Nobody;

    internal string OwnerOf(TKey id) => this[id].Owner;

    internal KeyValuePair<TKey, OwnerEntry>[] ToArray() => entries.ToArray();

    /// <summary>
    /// Records a change in ownership, if it is newer than what we know
    /// </summary>
    internal bool Record(TKey id, string owner, int number)
    {
        var next = new OwnerEntry(owner, number);

        if (!Supersedes(next, this[id])) return false;

        entries[id] = next;

        return true;
    }

    /// <summary>
    /// A change made here, numbered past every one we know of so it supersedes them
    /// </summary>
    internal OwnerEntry Change(TKey id, string owner)
    {
        var next = new OwnerEntry(owner, this[id].Number + 1);

        entries[id] = next;

        return next;
    }

    internal void Forget(TKey id) => entries.Remove(id);

    internal void Clear() => entries.Clear();

    private static bool Supersedes(OwnerEntry next, OwnerEntry current)
    {
        if (next.Number != current.Number) return next.Number > current.Number;

        if (next.Owner == current.Owner || next.Owner.Length == 0) return false;

        return current.Owner.Length == 0 || string.CompareOrdinal(next.Owner, current.Owner) < 0;
    }
}

/// <summary>
/// An owner, empty for nobody, and how many changes of hands it took to get there
/// </summary>
internal readonly record struct OwnerEntry(string Owner, int Number);