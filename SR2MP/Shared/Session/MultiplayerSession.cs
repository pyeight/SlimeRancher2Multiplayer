using System.Collections;
using System.Net;
using MelonLoader.Utils;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Options;
using SR2MP.Client.Managers;
using SR2MP.Components.Player;
using SR2MP.Components.UI;
using SR2MP.Components.UI.Native;
using SR2MP.Net;
using SR2MP.Shared.Utils;

namespace SR2MP.Shared.Session;

/// <summary>
/// Hosting and joining (without any UI) and the commands
/// </summary>
internal static class MultiplayerSession
{
    internal static event Action? OnStateChanged;

    internal static string Status { get; private set; } = string.Empty;
    internal static string Error { get; private set; } = string.Empty;
    internal static string JoinCode { get; private set; } = string.Empty;

    /// <summary>
    /// The password required to join a world
    /// </summary>
    internal static string HostPassword { get; set; } = string.Empty;

    /// <summary>
    /// Sets the password required to join a world
    /// </summary>
    internal static void SetHostPassword(string password)
    {
        password = password.Trim();

        HostPassword = password;

        if (Main.Server.IsRunning)
            Main.Server.SetPassword(HostPassword);
    }

    /// <summary>
    /// Whether the host's IP is hidden and data strictly goes through the relay
    /// </summary>
    internal static bool HideAddress { get; set; } = true;

    /// <summary>
    /// Whether the next join attempt required a password
    /// </summary>
    internal static bool PasswordNeeded { get; private set; }

    internal static bool Busy { get; private set; }
    internal static bool WaitingForWorld { get; private set; }

    private const float WorldWaitSeconds = 120f;

    /// <summary>
    /// The multiplayer save
    /// </summary>
    internal const int SaveSlot = 1919;

    private static bool? listed;
    private static bool subscribedToCodeChanges;

    /// <summary>
    /// Whether the world you host is shown in the server browser
    /// </summary>
    internal static bool Listed
    {
        get => listed ??= ReadListed();
        set
        {
            if (listed == value) return;

            listed = value;
            SaveListed(value);

            if (Main.Server.IsRunning)
                Main.Server.SetListed(value);

            Changed();
        }
    }

    /// <summary>
    /// Server browser world show toggling
    /// </summary>
    internal static void ToggleListed()
    {
        if (Direct && Main.Server.IsRunning) return;

        if (Listed)
        {
            Listed = false;
            return;
        }

        OnlineGate.Require(() =>
        {
            Listed = true;

            if (Main.Server.IsRunning && string.IsNullOrEmpty(JoinCode))
                PublishSession(false, null);
        }, message =>
        {
            Error = message;
            Changed();
        });
    }

    private static string ListedPath => Path.Combine(MelonEnvironment.UserDataDirectory, "SR2MP", "listed");

    private static bool ReadListed()
    {
        try
        {
            return File.Exists(ListedPath) && File.ReadAllText(ListedPath).Trim() == "1";
        }
        catch
        {
            return false;
        }
    }

    private static void SaveListed(bool value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ListedPath)!);
            File.WriteAllText(ListedPath, value ? "1" : "0");
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not remember the listing choice: {ex.Message}");
        }
    }

    /// <summary>
    /// A world opened by port only, without a code or listing
    /// </summary>
    internal static bool Direct { get; private set; }

    /// <summary>
    /// Remembers the name the world is listed under
    /// </summary>
    internal static void SetWorldName(string name)
    {
        Main.StoreConfigValue("world_name", name.Trim());

        if (Main.Server.IsRunning) Main.Server.SetName(Main.WorldName);
    }

    internal static void Host(ushort port)
    {
        Clear();

        RunInWorld(() =>
        {
            Main.Server.Start(port, true);
            Main.StoreConfigValue("host_port", port.ToString());

            Direct = true;
            Status = string.Empty;
            Changed();
        });
    }

    internal static void HostAutomatically()
    {
        if (Busy) return;

        Clear();

        RunInWorld(() =>
        {
            Direct = false;
            var first = 49152 + UnityEngine.Random.Range(0, 12000);

            Main.Server.Start(first, first + 200, true);

            if (!Main.Server.IsRunning)
            {
                Fail("Could not open a port to host on.");
                return;
            }

            PublishSession(true, null);
        });
    }

    /// <summary>
    /// Asks the online service for a join code and the router for a port, if wanted
    /// </summary>
    private static void PublishSession(bool mapPort, IPEndPoint? tunnel)
    {
        JoinCode = string.Empty;
        Status = "Checking the terms...";
        Changed();

        OnlineGate.Require(() => PublishNow(mapPort, tunnel), message =>
        {
            Status = string.Empty;
            Error = $"{message} Players can still join with your address and port";
            Changed();
        });
    }

    private static void PublishNow(bool mapPort, IPEndPoint? tunnel)
    {
        if (!subscribedToCodeChanges)
        {
            subscribedToCodeChanges = true;

            Main.Server.CodeChanged += code => MainThreadDispatcher.Instance.Enqueue(() =>
            {
                if (!Main.Server.IsRunning) return;

                JoinCode = code;
                Changed();
            });

            Main.Server.Revoked += () => MainThreadDispatcher.Instance.Enqueue(DataWasDeleted);
        }

        JoinCode = string.Empty;
        Status = mapPort ? "Looking for a way in to the session..." : "Requesting a join code...";
        Changed();

        var name = Main.WorldName;
        var shown = Listed;

        _ = Task.Run(async () =>
        {
            var (code, error) = await Main.Server.PublishAsync(name, shown, mapPort, tunnel);

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                if (!Main.Server.IsRunning) return;

                Status = string.Empty;

                if (code != null)
                    JoinCode = code;
                else
                    Error = $"{error} Players can still join with your address and port";

                Changed();
            });
        });
    }

    // Deleted from the game or on the website, either way the world can't stay online
    private static void DataWasDeleted()
    {
        if (!Main.Server.IsRunning) return;

        Main.Server.GoOffline();

        JoinCode = string.Empty;
        Status = string.Empty;
        Listed = false;
        Error = "Your online data was deleted, this world is no longer online";

        ChatOverlay.Instance.RegisterSystemMessage(Error,
            $"SYSTEM_DATA_DELETED_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", ChatOverlay.SystemMessageClose);

        Changed();
    }

    internal static void StopHosting()
    {
        Main.Server.Close();

        Clear();
    }

    internal static void JoinWithCode(string code, string password = "")
    {
        Clear();

        code = code.Trim();

        if (code.Length < 4)
        {
            Fail("Enter a join code first");
            return;
        }

        OnlineGate.Require(() => RunInWorld(() => JoinByCode(code, password)), Fail);
    }

    /// <summary>
    /// Joins a world picked from the server list
    /// </summary>
    internal static void JoinListed(string sessionId, string password = "")
    {
        Clear();

        OnlineGate.Require(() => JoinListedNow(sessionId, password), Fail);
    }

    private static void JoinListedNow(string sessionId, string password)
    {
        RunInWorld(() =>
        {
            Busy = true;
            Status = "Joining the world...";
            Changed();

            _ = Task.Run(async () =>
            {
                var error = await Main.Client.JoinListedAsync(sessionId, password);

                MainThreadDispatcher.Instance.Enqueue(() =>
                {
                    Busy = false;

                    if (error != null)
                    {
                        Fail(error);
                        return;
                    }

                    Status = "Connecting...";
                    Changed();
                });
            });
        });
    }

    private static void JoinByCode(string code, string password)
    {
        Busy = true;
        Status = "Looking up the join code...";
        Changed();

        _ = Task.Run(async () =>
        {
            var error = await Main.Client.JoinWithCodeAsync(code, password);

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                Busy = false;

                if (error != null)
                {
                    Fail(error);
                    return;
                }

                Status = "Connecting...";
                Changed();
            });
        });
    }

    internal static void JoinManually(string host, ushort port, string password = "")
    {
        Clear();

        if (string.IsNullOrWhiteSpace(host))
        {
            Fail("Enter an address first");
            return;
        }

        var resolved = Resolve(host);

        if (resolved == null)
        {
            Fail("That address could not be resolved");
            return;
        }

        Connect(resolved, port, password);
    }

    internal static void Leave()
    {
        Main.Client.Disconnect();
        Clear();
    }

    private static void Connect(string ip, ushort port, string password)
    {
        Main.StoreConfigValue("recent_ip", ip);
        Main.StoreConfigValue("recent_port", port.ToString());

        Status = "Connecting...";
        Changed();

        RunInWorld(() => Main.Client.Connect(ip, port, password));
    }

    private static string? Resolve(string host)
    {
        if (host.StartsWith('[') && host.EndsWith(']'))
            host = host[1..^1];

        if (IPAddress.TryParse(host, out _)) return host;

        try
        {
            var addresses = Dns.GetHostAddresses(host);

            if (addresses.Length > 0) return addresses[0].ToString();

            SrLogger.LogWarning("Could not resolve hostname: no addresses returned");
        }
        catch
        {
            SrLogger.LogWarning("Could not resolve hostname (are you connected to the internet?)");
        }

        return null;
    }

    /// <summary>
    /// Does <paramref name="action"/> in a world, this one or the multiplayer save once it's loaded
    /// </summary>
    private static void RunInWorld(Action action)
    {
        if (inGame)
        {
            MultiplayerMenu.CloseForSession();
            Invoke(action);
            return;
        }

        try
        {
            SaveFileEUtil.DeleteSaveBySlotIndex(SaveSlot);
        }
        catch (Exception ex)
        {
            Fail($"Could not clear the multiplayer save: {ex.Message}");
            return;
        }

        if (!StartMultiplayerSave())
        {
            Fail("The multiplayer save could not be created");
            return;
        }

        WaitingForWorld = true;
        Status = "Loading the multiplayer world...";
        Changed();

        MultiplayerMenu.CloseForSession();

        StartCoroutine(WaitForWorld(action));
    }

    private static bool StartMultiplayerSave()
    {
        try
        {
            var definitions = new CppCollections.List<OptionsItemDefinition>();

            foreach (var definition in Resources.FindObjectsOfTypeAll<OptionsItemDefinition>())
                definitions.Add(definition);

            SaveFileEUtil.SkipNextIntro();

            autoSaveDirector.StartNewGame(
                SaveSlot,
                new GameSettingsModel(
                    definitions.Cast<CppCollections.IEnumerable<OptionsItemDefinition>>()
                )
            );

            return true;
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"StartMultiplayerSave failed: {ex}");
            return false;
        }
    }

    private static IEnumerator WaitForWorld(Action action)
    {
        var waited = 0f;

        while (!inGame && waited < WorldWaitSeconds)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        var steady = 0;
        var settling = 0f;

        while (steady < WorldSteadyFrames && settling < WorldSettleSeconds)
        {
            steady = WorldReady() ? steady + 1 : 0;
            settling += Time.unscaledDeltaTime;

            yield return null;
        }

        if (steady < WorldSteadyFrames)
            SrLogger.LogWarning($"The world was still not complete after {WorldSettleSeconds:0} seconds (waiting on: {notReady}); joining anyway");

        yield return new WaitForSecondsRealtime(WorldGraceSeconds);

        WaitingForWorld = false;

        if (!inGame)
        {
            Fail("The save did not finish loading in time");
            yield break;
        }

        Status = string.Empty;

        Invoke(action);
    }

    private const int WorldSteadyFrames = 45;
    private const float WorldSettleSeconds = 40f;
    private const float WorldGraceSeconds = 3f;

    private static string notReady = "";

    private static bool WorldReady()
    {
        try
        {
            if (!inGame) return Not("inGame");

            var loader = SystemContext.Instance.SceneLoader;

            if (loader.IsSceneLoadInProgress || !loader.IsCurrentSceneGroupGameplay()) return Not("scene");

            var player = SceneContext.Instance?.player;

            if (!player) return Not("player");

            if (!NetworkWeatherManager.Director) return Not("weather director");

            return NetworkPlayer.FindLocalVacShape() != null ? true : Not("vac shape");
        }
        catch (Exception ex)
        {
            return Not(ex.GetType().Name);
        }
    }

    private static bool Not(string what)
    {
        notReady = what;

        return false;
    }

    private static void Invoke(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Fail($"Could not start the session: {ex.Message}");
            return;
        }

        Changed();
    }

    internal static void Clear()
    {
        PasswordNeeded = false;
        Status = string.Empty;
        Error = string.Empty;
        Busy = false;
        WaitingForWorld = false;

        if (!Main.Server.IsRunning)
            JoinCode = string.Empty;

        Changed();
    }

    private static void Fail(string message)
    {
        PasswordNeeded = message == Client.SR2MPClient.PasswordRequired;
        Busy = false;
        WaitingForWorld = false;
        Status = string.Empty;
        Error = message;

        SrLogger.LogWarning($"Multiplayer: {message}");

        Changed();

        MultiplayerMenu.Show();
    }

    private static void Changed()
    {
        try
        {
            OnStateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"A multiplayer state listener threw: {ex}");
        }
    }
}