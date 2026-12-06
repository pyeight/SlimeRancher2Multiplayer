using SR2MP.Packets.Player;

namespace SR2MP.Net;

/// <summary>
/// Who is in the session
/// </summary>
internal static class PlayerIndex
{
    private static readonly PlayerTable Table = new();

    private static bool wired;

    /// <summary>
    /// Raised for every change to who is here
    /// </summary>
    internal static event Action<PlayerChange>? Changed;

    /// <summary>
    /// The slot standing for a player, or null if they are not in the list
    /// </summary>
    internal static ushort? SlotOf(string playerId) => Table.SlotOf(playerId);

    /// <summary>
    /// The player a slot stands for now, or null if nobody holds it
    /// </summary>
    internal static string? IdOf(ushort slot) => Table.IdOf(slot);

    internal static PlayerEntry? Find(string playerId) => Table.Find(playerId);

    internal static IEnumerable<PlayerEntry> All => Table.All;

    /// <summary>
    /// Puts the host in the list when the world opens
    /// </summary>
    internal static void StartAsHost(string playerId, string username)
    {
        Wire();

        Table.SetHost(playerId, username);
    }

    internal static void HostJoin(string playerId, string username, bool verified)
    {
        Raise(Table.Join(playerId, Sanitize.Name(username), verified));
        Broadcast();
    }

    internal static void HostLeave(string playerId)
    {
        var change = Table.Leave(playerId);

        if (change == null) return;

        Raise(new[] { change.Value });
        Broadcast();
    }

    internal static void HostRename(string playerId, string username)
    {
        var change = Table.Rename(playerId, Sanitize.Name(username));

        if (change == null) return;

        Raise(new[] { change.Value });
        Broadcast();
    }

    private static void Broadcast()
    {
        if (!Main.Server.IsRunning) return;

        Main.Server.SendToAll(new PlayerIndexPacket { Entries = Table.Snapshot() });
    }

    /// <summary>
    /// Takes the host's list as the truth
    /// </summary>
    internal static void ClientApply(PlayerEntry[] entries)
    {
        Wire();

        foreach (var entry in entries) entry.Username = Sanitize.Name(entry.Username);

        Raise(Table.Apply(entries));
    }

    internal static void Clear() => Table.Clear();

    private static void Raise(IEnumerable<PlayerChange> changes)
    {
        foreach (var change in changes)
        {
            try
            {
                Changed?.Invoke(change);
            }
            catch (Exception ex)
            {
                SrLogger.LogError($"A player index listener threw for {change.Kind} {change.Entry.PlayerId}: {ex}");
            }
        }
    }

    private static void Wire()
    {
        if (wired) return;

        wired = true;

        Changed += React;
    }

    /// <summary>
    /// Updates the list to a player change
    /// </summary>
    private static void React(PlayerChange change)
    {
        var id = change.Entry.PlayerId;

        switch (change.Kind)
        {
            case PlayerChangeKind.Left:
                if (id == LocalID) return;

                if (PlayerObjects.TryGetValue(id, out var playerObject))
                {
                    if (playerObject) Object.Destroy(playerObject);

                    PlayerObjects.Remove(id);
                }

                PlayerManager.RemovePlayer(id);
                break;

            case PlayerChangeKind.Renamed:
                var player = PlayerManager.GetPlayer(id);

                if (player != null) player.Username = change.Entry.Username;

                break;
        }
    }
}