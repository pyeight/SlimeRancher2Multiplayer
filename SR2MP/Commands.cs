using System.Net;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;
using SR2MP.Client.Models;
using SR2MP.Components.UI;
using SR2MP.Components.UI.Native;
using SR2MP.Net;
using SR2MP.Shared.Session;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;
using Starlight.Enums;
using Starlight.Storage;

namespace SR2MP;

internal sealed class HostCommand : StarlightCommand
{
    private static Server.SR2MPServer? server;

    public override string ID => "host";
    public override string Usage => "host <port>";

    public override bool Execute(string[] args)
    {
        if (args.Length < 1)
        {
            SendError("You need to specify a port!");
            return false;
        }
        
        MenuEUtil.CloseOpenMenu();
        server = Main.Server;
        server.Start(int.Parse(args[0]), true);
        SrLogger.LogMessage("Host command executed!");
        return true;
    }
}

internal sealed class AutoHostCommand : StarlightCommand
{
    public override string ID => "autohost";
    public override string Usage => "autohost";

    public override bool Execute(string[] args)
    {
        MenuEUtil.CloseOpenMenu();
        MultiplayerSession.HostAutomatically();
        SrLogger.LogMessage("Autohost command executed!");
        return true;
    }
}

internal sealed class ChatCommand : StarlightCommand
{
    public override string ID { get; } = "chat";
    public override string Usage { get; } = "chat <text>";

    public override bool Execute(string[] args)
    {
        if (args.Length == 0)
        {
            SendError("Input a chat message first!");
            return false;
        }

        ChatOverlay.Say(string.Join(' ', args));

        SrLogger.LogMessage("Chat command executed!");

        return true;
    }
}

internal sealed class TeleportCommand : StarlightCommand
{
    public override string ID => "teleport";
    public override string Usage => "teleport <player> or teleport <x> <y> <z>";
    public override string Description => "Takes you to another player or to a position";
    public override CommandType type => CommandType.Warp | CommandType.Cheat;

    public override List<string>? GetAutoComplete(int argIndex, string[] args)
        => argIndex == 0 ? Others().Select(NameOf).ToList() : null;

    public override bool Execute(string[] args)
    {
        if (args.Length == 0) return SendUsage();
        if (!inGame) return SendLoadASaveFirst();

        var traveller = SceneContext.Instance.Player ? SceneContext.Instance.Player.GetComponent<TeleportablePlayer>() : null;

        if (!traveller) return SendNullTeleportablePlayer();

        if (TryReadPosition(args, out var position))
            return Go(traveller!, traveller!.SceneGroup, position, position.ToString());

        var wanted = string.Join(' ', args);
        var found = Find(wanted);

        if (found.Count == 0)
            return SendError(Others().Any() ? $"There is no player called {wanted}" : "There is nobody else here");

        if (found.Count > 1)
            return SendError($"Which one: {string.Join(", ", found.Select(NameOf))}?");

        var player = found[0];

        if (player.Updates == 0 || player.SceneGroup < 0) return SendError($"{NameOf(player)} is still loading");

        var group = player.SceneGroup == NetworkSceneManager.PersistentIdOf(SystemContext.Instance.SceneLoader.CurrentSceneGroup)
            ? traveller!.SceneGroup
            : NetworkSceneManager.GetSceneGroup(player.SceneGroup);

        return Go(traveller!, group, player.Position, NameOf(player));
    }

    private bool Go(TeleportablePlayer traveller, SceneGroup group, Vector3 position, string where)
    {
        var error = new Warp(group, position, traveller.transform.rotation).WarpPlayerThere();

        if (error != StarlightError.NoError) return SendError($"Could not teleport to {where}: {error}");

        SendMessage($"Teleported to {where}");
        return true;
    }

    private static bool TryReadPosition(string[] args, out Vector3 position)
    {
        position = default;

        if (args.Length != 3) return false;

        for (var i = 0; i < 3; i++)
        {
            if (!float.TryParse(args[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value)) return false;

            position[i] = value;
        }

        return true;
    }

    private static List<RemotePlayer> Find(string wanted)
    {
        var others = Others().ToList();

        foreach (var fits in new Func<string, bool>[]
                 {
                     name => name.Equals(wanted, StringComparison.OrdinalIgnoreCase),
                     name => name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase),
                     name => name.Contains(wanted, StringComparison.OrdinalIgnoreCase)
                 })
        {
            var found = others.Where(player => fits(NameOf(player))).ToList();

            if (found.Count > 0) return found;
        }

        return new List<RemotePlayer>();
    }

    private static IEnumerable<RemotePlayer> Others() => PlayerManager.GetAllPlayers().Where(player => player.PlayerId != LocalID);

    private static string NameOf(RemotePlayer player) => Sanitize.PlainName(player.Username);
}

internal sealed class ConnectCommand : StarlightCommand
{
    public override string ID => "connect";
    public override string Usage => "connect <ip/domain[:port]>";

    public override bool Execute(string[] args)
    {
        MenuEUtil.CloseOpenMenu();

        if (args.Length < 1)
        {
            SendError("Usage: connect <ip/domain[:port]>");
            return false;
        }

        var input = args[0];
        string ip;
        int port;

        if (input.Contains(':'))
        {
            var split = input.Split(':');
            ip = split[0];

            if (!int.TryParse(split[1], out port))
                return false;
        }
        else
        {
            ip = input;
            if (args.Length < 2 || !int.TryParse(args[1], out port))
                return false;
        }

        if (ip.StartsWith("[") && ip.EndsWith("]"))
        {
            ip = ip[1..^1];
        }

        try
        {
            var addresses = Dns.GetHostAddresses(ip);
            if (addresses.Length > 0)
            {
                ip = addresses[0].ToString();
            }
            else
            {
                SrLogger.LogWarning("That is not a valid IP address", SrLogTarget.Both);
                return false;
            }
        }
        catch
        {
            SrLogger.LogWarning("IP address could not be resolved! (are you connected to the internet?)", SrLogTarget.Both);
            return false;
        }

        SrLogger.LogMessage("Connect command executed!", SrLogTarget.Both);
        Main.Client.Connect(ip, port);
        return true;
    }
}

internal sealed class ResyncAllCommand : StarlightCommand
{
    public override string ID => "resync";
    public override string Usage => "resync";

    public override bool Execute(string[] args)
    {
        if (Main.Client.IsConnected)
            Main.Server.ReSyncManager.RequestResync();

        if (Main.Server.IsRunning)
            Main.Server.ReSyncManager.SynchronizeAll();

        SrLogger.LogMessage("Resync command executed!", SrLogTarget.Both);
        return true;
    }
}

internal sealed class AddSprinklesCommand : StarlightCommand
{
    public override string ID => "addsprinkles";
    public override string Usage => "addsprinkles <amount>";

    public override bool Execute(string[] args)
    {
        if (Main.Client.IsConnected || Main.Server.IsRunning)
        {
            if (!Main.AllowCheats)
            {
                SendError("Cheats are disabled on this server!");
                return false;
            }
        }
        
        if (args.Length < 1 || !int.TryParse(args[0], out var amount))
        {
            SendError("Usage: addsprinkles <amount>");
            return false;
        }

        if (!Extensions.TryAddSprinkles(amount))
        {
            SendError("Could not add sprinkles");
            return false;
        }

        SrLogger.LogMessage($"Added {amount} sprinkle(s)!");
        return true;
    }
}

public sealed class RemoveExceptionsCommand : StarlightCommand
{
    public override string ID => "removeexceptions";
    public override string Usage => "removeexceptions";

    public override bool Execute(string[] args)
    {
        Firewall.RemoveAllExceptions();
        SrLogger.LogMessage("Removed all exceptions!", SrLogTarget.Both);
        return true;
    }
}

public sealed class ToggleGuiCommand : StarlightCommand
{
    public override string ID => "togglegui";
    public override string Usage => "togglegui";

    public override bool Execute(string[] args)
    {
        MenuEUtil.GetMenu<MultiplayerMenu>()?.Open();
        SrLogger.LogMessage("opened the multiplayer screen!");
        return true;
    }
}

public sealed class ToggleChatCommand : StarlightCommand
{
    public override string ID => "togglechat";
    public override string Usage => "togglechat";

    public override bool Execute(string[] args)
    {
        ChatOverlay.Instance.Toggle();
        SrLogger.LogMessage("toggled the chat!");
        return true;
    }
}

internal sealed class BackupSaveCommand : StarlightCommand
{
    public override string ID => "backupsave";
    public override string Usage => "backupsave";

    public override bool Execute(string[] args)
    {
        if (!SaveBackupManager.BackupNow())
        {
            SendError("Could not back up the save, see melonloader console for details.");
            return false;
        }

        SrLogger.LogMessage($"Save backed up to {SaveBackupManager.BackupRoot}");
        return true;
    }
}