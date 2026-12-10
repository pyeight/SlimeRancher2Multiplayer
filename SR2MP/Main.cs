using System.Reflection;
using Il2CppTMPro;
using MelonLoader;
using MelonLoader.Utils;
using Starlight.Expansion;
using SR2MP.Client;
using SR2MP.Components.FX;
using SR2MP.Components.Player;
using SR2MP.Components.Time;
using SR2MP.Components.UI;
using SR2MP.Components.UI.Native;
using SR2MP.Components.Voice;
using SR2MP.Packets.Utils;
using SR2MP.Server;
using SR2MP.Shared.Managers;
using SR2MP.Shared.ModSupport;
using SR2MP.Shared.Session;
using SR2MP.Shared.Utils;
using Starlight.Enums;
using Starlight.Saving;
using Starlight.Storage;
using UnityEngine.UI;

namespace SR2MP;

/// <summary>
/// The main expansion class serving as the core entry point and configuration hub for the multiplayer environment.
/// </summary>
[StarlightLoadExpansion]
public sealed class Main : StarlightExpansionV01
{
    protected override StarlightPackageInfo info => new ()
    {
        ID = BuildInfo.ID,
        Name = BuildInfo.Name,
        Author = BuildInfo.Author,
        CoAuthors = BuildInfo.CoAuthors,
        Contributors = BuildInfo.Contributors,
        Description = BuildInfo.Description,
        SourceCode = BuildInfo.SourceCode,
        Version = BuildInfo.Version,
        Nexus = BuildInfo.Nexus,
        Discord = BuildInfo.Discord,
        UsePrism = BuildInfo.UsePrism,
        IconPath = "Assets/PlayerMarker.png",
        
        LoadTime = ExpansionLoadTime.Startup,
        UnloadTime = ExpansionUnloadTime.Never,
        MultiplayerRequirement = MultiplayerRequirement.ServerAndClient,
    };

    /// <summary>
    /// Seeded randomness for the mod
    /// </summary>
    public static Randoms ModRandomization { get; } = new();

    /// <summary>
    /// Gets the active multiplayer client instance.
    /// </summary>
    public static SR2MPClient Client { get; private set; }

    /// <summary>
    /// Gets the active multiplayer server instance.
    /// </summary>
    public static SR2MPServer Server { get; private set; }

    internal static readonly Assembly Core = typeof(Main).Assembly;

    private static MelonPreferences_Category preferences;

    /// <summary>
    /// Gets the local player's username string from preferences.
    /// </summary>
    public static string RawUsername => preferences.GetEntry<string>("username").Value;

    /// <summary>
    /// Gets the hosted world's name, empty when it's made from the username
    /// </summary>
    public static string ChosenWorldName => preferences.GetEntry<string>("world_name").Value?.Trim() ?? string.Empty;

    public static string WorldName
    {
        get
        {
            var chosen = preferences.GetEntry<string>("world_name").Value?.Trim() ?? string.Empty;

            if (chosen.Length >= 2) return chosen.Length > 32 ? chosen[..32] : chosen;

            return string.IsNullOrWhiteSpace(RawUsername) ? "Ranching Together" : $"{RawUsername}'s world";
        }
    }

    /// <summary>
    /// Gets the local player's username color as hex.
    /// </summary>
    public static string UsernameColor => preferences.GetEntry<string>("username_color").Value;

    /// <summary>
    /// Gets the local player's display name with color
    /// </summary>
    public static string Username
    {
        get
        {
            var name = RawUsername;
            var color = UsernameColor;

            return Extensions.IsValidHexColor(color) ? $"<color=#{color}>{name}</color>" : name;
        }
    }

    /// <summary>
    /// Gets a value indicating whether cheats are allowed based on the user's local configuration.
    /// </summary>
    public static bool AllowCheats => preferences.GetEntry<bool>("allow_cheats").Value;
    
    /// <summary>
    /// Gets a value indicating whether ringtail statuing is enabled or not.
    /// </summary>
    public static bool AllowRingtail => preferences.GetEntry<bool>("allow_ringtail").Value;

    /// <summary>
    /// Gets a value indicating whether radiant slimes have special sync
    /// </summary>
    public static bool SyncRadiants => preferences.GetEntry<bool>("sync_radiants").Value;

    /// <summary>
    /// Gets a value indicating whether this player has disabled gathering achievements in total.
    /// it does not affect what this client broadcasts, only whether achievements are locally granted.
    /// </summary>
    public static bool DisableAchievements => preferences.GetEntry<bool>("disable_achievements").Value;

    /// <summary>
    /// Gets a value indicating whether streamer mode is enabled, which typically hides sensitive information like IP addresses.
    /// </summary>
    public static bool StreamerMode => preferences.GetEntry<bool>("streamer_mode").Value;

    /// <summary>
    /// Gets a value indicating whether a slime's AI only runs on the machine that owns it
    /// </summary>
    internal static bool SlimeAiGate => preferences.GetEntry<bool>("slime_ai_gate").Value;

    /// <summary>
    /// Gets a value indicating whether upgrades are shared
    /// </summary>
    internal static bool SeparateUpgrades => preferences.GetEntry<bool>("separate_upgrades").Value;

    
    // Voice chat stuff
    internal static bool VoiceEnabled => preferences.GetEntry<bool>("voice_enabled").Value;
    internal static bool VoiceOpenMic => preferences.GetEntry<bool>("voice_open_mic").Value;
    internal static string VoiceDevice => preferences.GetEntry<string>("voice_device").Value;
    internal static float VoiceInputGain => Math.Clamp(preferences.GetEntry<float>("voice_input_gain").Value, 0.5f, 3f);
    internal static float VoiceOutputVolume => Math.Clamp(preferences.GetEntry<float>("voice_output_volume").Value, 0f, 2f);
    internal static float VoiceThreshold => Math.Clamp(preferences.GetEntry<float>("voice_threshold").Value, 0f, 0.5f);
    internal static float VoiceRange => Math.Clamp(preferences.GetEntry<float>("voice_range").Value, 5f, 500f);
    internal static bool VoiceProximity => preferences.GetEntry<bool>("voice_proximity").Value;
    internal static bool VoiceIndicatorShown => preferences.GetEntry<bool>("voice_indicator").Value;

    // Host stuff
    internal static string SavedConnectPort => preferences.GetEntry<string>("recent_port").Value;
    internal static string SavedConnectIP => preferences.GetEntry<string>("recent_ip").Value;
    internal static string SavedHostPort => preferences.GetEntry<string>("host_port").Value;
    internal static bool SetupUI => preferences.GetEntry<bool>("internal_setup_ui_new_new").Value;
    internal static bool PacketSizeLogging => preferences.GetEntry<bool>("packet_size_log").Value;
    internal static bool PacketAcknowledgeLogging => preferences.GetEntry<bool>("packet_ack_log").Value;
    internal static bool SaveBackups => preferences.GetEntry<bool>("save_backups").Value;
    internal static bool SaveBackupPruning => preferences.GetEntry<bool>("save_backup_pruning").Value;
    internal static int SaveBackupCount => Math.Max(1, preferences.GetEntry<int>("save_backup_count").Value);
    internal static bool SaveBackupDisableForced => preferences.GetEntry<bool>("save_backup_disable_forced").Value;
    // internal static bool RemoteGadgetPreviewShaders => preferences.GetEntry<bool>("remote_gadget_preview_shaders").Value;
    internal static bool RemoteGadgetPreviewShaders = false;

    internal static bool RockPlortBug => preferences.GetEntry<bool>("the_rock_plorts_are_coming").Value;

    /// <inheritdoc/>
    public override void OnLateInitialize()
    {
        preferences = MelonPreferences.CreateCategory("SR2MP");

        void Hidden<T>(string key, T value) => preferences.CreateEntry(key, value, is_hidden: true);

        void Shown<T>(string key, T value, string label) => preferences.CreateEntry(key, value, display_name: label);

        Hidden("username", "Player");
        Hidden("username_color", "FFFFFF");
        Hidden("allow_cheats", false);
        preferences.CreateEntry("streamer_mode", false, display_name: "Streamer Mode");
        preferences.CreateEntry("disable_achievements", true, display_name: "Disable Achievements");

        preferences.CreateEntry("recent_port", string.Empty, is_hidden: true);
        preferences.CreateEntry("recent_ip", string.Empty, is_hidden: true);
        Hidden("host_port", "1919");
        preferences.CreateEntry("firewall_exceptions", string.Empty, is_hidden: true);

        Firewall.Initialize(preferences.GetEntry<string>("firewall_exceptions"));

        Shown("packet_size_log", false, "Packet Size Logging");
        preferences.CreateEntry("packet_ack_log", true, display_name: "Packet Acknowledge Logging");
        // preferences.CreateEntry("remote_gadget_preview_shaders", false, display_name: "Remote Gadget Preview Hologram Shader");

        preferences.CreateEntry("save_backups", true, display_name: "Automatic Save Backups");
        preferences.CreateEntry("save_backup_pruning", false, display_name: "Delete Old Save Backups");
        preferences.CreateEntry("save_backup_count", 10, display_name: "Save Backups To Keep (per save)");
        preferences.CreateEntry("save_backup_disable_forced", false, display_name: "Also Skip Host & Connect Backups (not recommended)");

        preferences.CreateEntry("slime_ai_gate", true, display_name: "Slime AI Only On The Owner (turn off if slimes look lifeless)");
        preferences.CreateEntry("separate_upgrades", false, display_name: "Separate Player Upgrades (host setting)");
        preferences.CreateEntry("world_name", string.Empty, display_name: "Name shown in the server browser (empty = your name's world)");

        preferences.CreateEntry("voice_enabled", true, display_name: "Voice Chat");
        preferences.CreateEntry("voice_open_mic", false, is_hidden: true);
        preferences.CreateEntry("voice_device", string.Empty, is_hidden: true);
        preferences.CreateEntry("voice_input_gain", 1.5f, is_hidden: true);
        preferences.CreateEntry("voice_output_volume", 1f, is_hidden: true);
        preferences.CreateEntry("voice_threshold", 0.02f, is_hidden: true);
        preferences.CreateEntry("voice_range", 40f, is_hidden: true);
        preferences.CreateEntry("voice_proximity", true, is_hidden: true);
        preferences.CreateEntry("voice_indicator", true, is_hidden: true);

        preferences.CreateEntry("internal_setup_ui_new_new", true, is_hidden: true);
        Hidden("license_notice_shown", false);

        preferences.CreateEntry(identifier: "the_rock_plorts_are_coming", default_value: false,
            display_name: "<color=#ff0000>The rock plorts are coming</color> <alpha=#66>(Rock Plort Mode), BREAKS SAVES!");
        
        preferences.CreateEntry("allow_ringtail", false);
        preferences.CreateEntry("sync_radiants", false, display_name: "Sync Radiant Slimes (lost-and-found, rarity)");

        InsertLicenseFiles();
        ShowLicenseNotice();

        Client = new SR2MPClient();
        Server = new SR2MPServer();
    }

    private static void ShowLicenseNotice()
    {
        if (preferences.GetEntry<bool>("license_notice_shown").Value) return;

        SrLogger.LogMessage("Ranching Together is licensed under the Ranching Together Source-Viewable License, version 1 (RT-SVL-1)");
        SrLogger.LogMessage("The online features (join codes, server browser) additionally need you to accept the Terms of Service and Privacy Policy in-game");

        StoreConfigValue("license_notice_shown", true);
    }

    /// <inheritdoc/>
    public override void OnInitialize()
    {
        LoadBundledAssemblies();
        AddLanguages(EmbeddedResourceEUtil.LoadString("Assets.translations.csv"));
    }

    internal static void SendToAllOrServer<T>(T packet) where T : IPacket
    {
        if (Client.IsConnected)
            Client.SendPacket(packet);

        if (Server.IsRunning)
            Server.SendToAll(packet);
    }

    /// <inheritdoc/>
    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        switch (sceneName)
        {
            case "SystemCore":
                StartupCheck.Initialize();
                MainThreadDispatcher.Initialize();
                DiscordRPCManager.Initialize();
                VacuumModificationsIntegration.Initialize();
                VoiceRunner.Publish();

                var forceTimeScale = new GameObject("SR2MP_TimeScale").AddComponent<ForceTimeScale>();
                Object.DontDestroyOnLoad(forceTimeScale.gameObject);

                var ui = new GameObject("SR2MP_UI").AddComponent<ChatOverlay>();
                Object.DontDestroyOnLoad(ui);

                Server.OnServerStarted += () =>
                {
                    CheatsEnabled = AllowCheats;
                    SessionSettings.AdoptHostPreferences();
                };

                Application.quitting += new Action(() =>
                {
                    DiscordRPCManager.Shutdown();

                    if (Server.IsRunning) Server.Close();
                    else if (Client.IsConnected) Client.Disconnect();
                });

                PlayerManager.OnPlayerAdded += _ => DiscordRPCManager.UpdatePresence();

                break;

            case "MainMenuEnvironment":
                InitializePlayer("BeatrixMainMenu", 0.85f);
                break;
        }
    }

    public override void AfterGameContext(GameContext gameContext)
    {
        ActorManager.Initialize(gameContext);
        NetworkSceneManager.BuildTables(gameContext);
        NetworkAmmoManager.Initialize();
        NetworkDroneManager.Initialize();
        NetworkEventManager.Initialize();
        NetworkTreasurePodManager.Initialize();
    }

    public override void AfterSaveDirector(AutoSaveDirector saveDirector) => MultiplayerMenuButtons.Publish();

    public override RootSave? OnSaveCustomSaveData(SavingGameSessionData savingGameSessionData)
    {
        if (!PlayerStateManager.HasStoredPlayers)
            return null;

        var save = new MultiplayerSaveData();
        PlayerStateManager.WriteInto(save);

        return save;
    }

    public override void OnEarlyCustomSaveDataReceived(RootSave saveRoot, LoadingGameSessionData loadingGameSessionData)
    {
        if (saveRoot is MultiplayerSaveData multiplayerSave)
            PlayerStateManager.LoadFrom(multiplayerSave);
        else
            PlayerStateManager.Forget();
    }

    public override void OnEarlyNoCustomSaveDataReceived(LoadingGameSessionData loadingGameSessionData)
        => PlayerStateManager.Forget();

    internal static void StoreConfigValue<T>(string key, T value)
    {
        preferences.GetEntry<T>(key).Value = value;

        preferences.SaveToFile(printmsg: false);
    }

    private static void LoadBundledAssemblies()
    {
        LoadBundledAssemblyResource("DiscordRPC");
        LoadBundledAssemblyResource("SharpOpenNat");

        LoadBundledAssemblyResource("NAudio.Core");
        LoadBundledAssemblyResource("NAudio.WinMM");
        LoadBundledAssemblyResource("NAudio.Wasapi");

        LoadBundledAssemblyResource("Concentus");
    }

    private static void LoadBundledAssemblyResource(string resourceName)
    {
        var fileName = $"{resourceName}.dll";

        try
        {
            if (AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetName().Name == resourceName))
            {
                SrLogger.LogMessage($"Dependency {fileName} is already loaded.");
                return;
            }

            var bytes = EmbeddedResourceEUtil.LoadResource($"Bundled.{fileName}");

            if (bytes == null)
            {
                SrLogger.LogWarning("Missing embedded dependency: " + fileName);
                return;
            }

            Assembly.Load(bytes);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to load {fileName}: {ex.Message}");
        }
    }

    private static void InsertLicenseFiles()
    {
        InsertLicenseFile("DiscordRPC");
        InsertLicenseFile("SharpOpenNat");
        InsertLicenseFile("NAudio");
    }

    private static void InsertLicenseFile(string resourceName)
    {
        var dirPath = Path.Combine(MelonEnvironment.UserDataDirectory, "SR2MP");
        var filePath = Path.Combine(dirPath, resourceName + ".lic.txt");

        if (File.Exists(filePath))
            return;

        try
        {
            if (!Directory.Exists(dirPath))
                Directory.CreateDirectory(dirPath);

            var bytes = EmbeddedResourceEUtil.LoadResource($"Bundled.{resourceName}.lic.txt");

            if (bytes == null)
            {
                SrLogger.LogWarning("Missing embedded dependency: " + resourceName + ".lic.txt");
                return;
            }

            File.WriteAllBytes(filePath,bytes);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Failed to extract license for {resourceName}: {ex}");
        }
    }

    private static bool instantiatedPlayer;
    private static void InitializePlayer(string objName, float scale)
    {
        if (instantiatedPlayer) return;
        instantiatedPlayer = true;
        
        PlayerPrefab = new GameObject("PLAYER");
        PlayerPrefab.SetActive(false);
        PlayerPrefab.transform.localScale = Vector3.one * scale;

        var audio = PlayerPrefab.AddComponent<SECTR_PointSource>();
        audio.instance = new SECTR_AudioCueInstance();

        var networkComponent = PlayerPrefab.AddComponent<NetworkPlayer>();

        var playerModel = Object.Instantiate(GameObject.Find(objName)).transform;
        playerModel.parent = PlayerPrefab.transform;
        playerModel.localPosition = Vector3.zero;
        playerModel.localRotation = Quaternion.identity;
        playerModel.localScale = Vector3.one;

        var name = new GameObject("Username")
        {
            transform = { parent = PlayerPrefab.transform, localPosition = Vector3.up * 3 }
        };

        var textComponent = name.AddComponent<TextMeshPro>();

        networkComponent.UsernamePanel = textComponent;

        var footstepFX = new GameObject("Footstep") { transform = { parent = PlayerPrefab.transform } };
        PlayerPrefab.AddComponent<NetworkPlayerFootstep>().SpawnAtTransform = footstepFX.transform;

        Object.DontDestroyOnLoad(PlayerPrefab);

        (CompassMarkerPrefab, MapMarkerPrefab) = MarkerPrefabs.Build();
    }
}