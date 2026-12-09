using Il2CppInterop.Runtime.Attributes;
using Il2CppTMPro;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Session;
using SR2MP.Shared.Utils;
using SR2MP.Shared.Voice;
using Starlight.Managers;
using Starlight.UI;
using Starlight.UI.Blueprints;
using UnityEngine.InputSystem.Utilities;
using SystemAction = System.Action;

namespace SR2MP.Components.UI.Native;

internal sealed partial class MultiplayerMenu
{
    private static string joinCodeInput = string.Empty;
    private static string joinPasswordInput = string.Empty;
    private static string joinAddressInput = string.Empty;
    private static string joinPortInput = string.Empty;
    private static string hostPortInput = string.Empty;
    private static string usernameInput = string.Empty;
    private static string usernameColorInput = string.Empty;

    private static int joinMode;
    private static int hostMode;
    private static string? kickConfirming;

    private static void LoadInputs()
    {
        joinAddressInput = Main.SavedConnectIP;
        joinPortInput = Main.SavedConnectPort;
        hostPortInput = Main.SavedHostPort;
        usernameInput = Main.RawUsername;
        usernameColorInput = Main.UsernameColor;
        copied.Clear();
        kickConfirming = null;
        itemsConfirming = null;
    }

    #region Join and host

    private static int playMode;
    private static int settingsPage;

    [HideFromIl2Cpp]
    private UIBlueprint PlayTab()
    {
        var children = new List<UIBlueprint>();

        children.AddRange(Modes(RowY(0), playMode, index =>
        {
            playMode = index;

            if (index == 2) MainThreadDispatcher.Instance.Enqueue(OpenedBrowser);

            Redraw();
        }, "Join code", "Manual", "Server Browser"));

        rowOffset = 1;

        try
        {
            if (playMode == 2)
            {
                if (BrowserTab() is PanelUIBlueprintV01 page) children.AddRange(page.Children);
            }
            else
            {
                children.AddRange(JoinForm());
            }
        }
        finally
        {
            rowOffset = 0;
        }

        return Body(children);
    }

    [HideFromIl2Cpp]
    private List<UIBlueprint> JoinForm()
    {
        var children = new List<UIBlueprint>();
        var row = 0;

        if (playMode == 0)
        {
            children.AddRange(Field("Join code", RowY(row++), joinCodeInput, value => joinCodeInput = value, "paste it here",
                WideBoxWidth, WideBoxX, null, true));
            children.AddRange(MaskedField("Password", RowY(row++), () => joinPasswordInput, value => joinPasswordInput = value,
                MultiplayerSession.PasswordNeeded ? "this world needs one" : "only if it has one", WideBoxWidth, WideBoxX, null, true));
        }
        else
        {
            children.AddRange(Field("Address", RowY(row++), joinAddressInput, value => joinAddressInput = value, "IP or domain",
                WideBoxWidth, WideBoxX, null, true));
            children.AddRange(Field("Port", RowY(row++), joinPortInput, value => joinPortInput = value, "1919",
                WideBoxWidth, WideBoxX, null, true));
            children.AddRange(MaskedField("Password", RowY(row++), () => joinPasswordInput, value => joinPasswordInput = value, "only if it has one",
                WideBoxWidth, WideBoxX, null, true));
        }

        children.Add(Button("Join", new Vector2(0, RowY(row++)), HalfWidth,
            playMode == 0 ? JoinByCode : JoinByAddress, false, 26f, RowHeight, !MultiplayerSession.Busy && !MultiplayerSession.WaitingForWorld));

        children.Add(inGame
            ? Note("Joining from here will overwrite your current world with the host's world", RowY(row + 1), 22f, "InWorld", UIColor.TextWarning)
            : Note("Your multiplayer save loads, then you connect to the world", RowY(row + 1), 20f));

        return children;
    }

    [HideFromIl2Cpp]
    private UIBlueprint SettingsPagesTab()
    {
        var children = new List<UIBlueprint>();

        children.AddRange(Modes(RowY(0), settingsPage, PickPage, "Profile", "Voice", "Keybinds", "Data"));

        rowOffset = 1;

        try
        {
            var page = settingsPage switch
            {
                0 => SettingsTab(),
                1 => VoiceTab(),
                2 => KeysTab(),
                _ => readingDocuments && viewing != null ? TermsTab() : DataTab()
            };

            if (page is PanelUIBlueprintV01 panel) children.AddRange(panel.Children);
        }
        finally
        {
            rowOffset = 0;
        }

        return Body(children);
    }

    private const int DataPage = 3;

    private static bool readingDocuments;

    private void PickPage(int index)
    {
        readingDocuments = false;

        if (index != DataPage) ForgetDataCode();

        settingsPage = index;

        Redraw();
    }

    private void JoinByCode()
    {
        MultiplayerSession.JoinWithCode(joinCodeInput.WithAllWhitespaceStripped(), joinPasswordInput);
        Redraw();
    }

    private void JoinByAddress()
    {
        var port = ParsePort(joinPortInput);

        if (port == 0)
        {
            SrLogger.LogWarning("Joining: The specified port is not a number from 1 to 65535");
            return;
        }

        MultiplayerSession.JoinManually(joinAddressInput.WithAllWhitespaceStripped(), port, joinPasswordInput);
        Redraw();
    }

    [HideFromIl2Cpp]
    private UIBlueprint HostTab()
    {
        var children = new List<UIBlueprint>
        {
            Note("Open a world so other people can join", RowY(0), 26f)
        };

        children.AddRange(Modes(RowY(1), hostMode, index => { hostMode = index; Redraw(); }, "Automatic", "Manual"));

        var open = hostMode == 0 ? RowY(7) : RowY(5);

        switch (hostMode)
        {
            case 0:
                children.Add(Note("The easiest way to play together - other players get a join code", RowY(2), 20f));

                children.AddRange(ListedSwitch(RowY(3)));
                children.AddRange(NameField(RowY(4)));
                children.AddRange(PasswordField(RowY(5)));

                children.AddRange(Switch("Hide my IP", RowY(6), MultiplayerSession.HideAddress,
                    () => { MultiplayerSession.HideAddress = !MultiplayerSession.HideAddress; Redraw(); }));

                break;

            default:
                children.AddRange(Field("Port", RowY(2), hostPortInput, value => hostPortInput = value, "1919"));

                children.Add(Note("No join code, not in the server browser - other players connect manually with IP and Port", RowY(3), 20f));

                children.AddRange(PasswordField(RowY(4)));
                open = RowY(5);
                break;
        }

        SystemAction opening = hostMode == 0 ? HostAutomatically : HostLocally;

        children.Add(Button(MultiplayerSession.Busy ? "Opening world..." : "Open the world", new Vector2(0, open), HalfWidth, opening,
            false, 26f, RowHeight, !MultiplayerSession.Busy));

        return Body(children);
    }

    private static string worldNameInput = string.Empty;

    [HideFromIl2Cpp]
    private List<UIBlueprint> NameField(float y)
    {
        worldNameInput = Main.ChosenWorldName;

        return Field("Name in the server browser", y, worldNameInput, value => worldNameInput = value,
            $"empty = {(string.IsNullOrWhiteSpace(Main.RawUsername) ? "Unnamed world" : Main.RawUsername + "'s world")}",
            HalfWidth, HalfX, _ => MultiplayerSession.SetWorldName(worldNameInput));
    }

    [HideFromIl2Cpp]
    private List<UIBlueprint> PasswordField(float y)
        => MaskedField("Server password", y, () => MultiplayerSession.HostPassword, value => MultiplayerSession.HostPassword = value.Trim(),
            "8+ characters recommended", HalfWidth, HalfX, MultiplayerSession.SetHostPassword);

    [HideFromIl2Cpp]
    private List<UIBlueprint> ListedSwitch(float y)
        => Switch("List it on the server browser", y, MultiplayerSession.Listed,
            MultiplayerSession.ToggleListed);

    private void HostAutomatically()
    {
        MultiplayerSession.HostAutomatically();
        Redraw();
    }

    private void HostLocally()
    {
        var port = ParsePort(hostPortInput);

        if (port == 0)
        {
            SrLogger.LogWarning("Hosting: The specified port is not a number from 1 to 65535");
            return;
        }

        MultiplayerSession.Host(port);
        Redraw();
    }

    #endregion

    #region The world

    [HideFromIl2Cpp]
    private UIBlueprint SessionTab()
    {
        var hosting = Main.Server.IsRunning;

        var children = new List<UIBlueprint>();

        var row = 0;

        if (!hosting)
            children.Add(Note(Main.Client.IsConnecting ? "Connecting to the world..." : "You are connected to a world",
                RowY(row++), 26f));

        if (hosting)
        {
            children.AddRange(JoinCodeRow(RowY(row++)));

            children.AddRange(Pair(
                "Cheats", CheatsEnabled,
                () => { SessionSettings.HostSetCheats(!CheatsEnabled); Redraw(); },
                "Proximity voice", VoiceSettings.Proximity,
                () => { SessionSettings.HostSetVoiceProximity(!VoiceSettings.Proximity); Redraw(); },
                RowY(row++)));

            if (MultiplayerSession.Direct)
                children.AddRange(Switch("Personal upgrades", RowY(row++), SessionSettings.SeparateUpgrades,
                    () => { SessionSettings.HostSetSeparateUpgrades(!SessionSettings.SeparateUpgrades); Redraw(); }));
            else
                children.AddRange(Pair(
                    "Personal upgrades", SessionSettings.SeparateUpgrades,
                    () => { SessionSettings.HostSetSeparateUpgrades(!SessionSettings.SeparateUpgrades); Redraw(); },
                    "List on browser", MultiplayerSession.Listed,
                    MultiplayerSession.ToggleListed,
                    RowY(row++)));

            if (!MultiplayerSession.Direct) children.AddRange(NameField(RowY(row++)));

            children.AddRange(PasswordField(RowY(row++)));
        }
        else
        {
            children.Add(Note(
                $"Cheats: {(CheatsEnabled ? "on" : "off")}   -   "
                + $"Voice: {(VoiceSettings.Proximity ? "proximity" : "global")}   -   "
                + $"Upgrades: {(SessionSettings.SeparateUpgrades ? "personal" : "shared")}",
                RowY(row++), 20f, "HostRules"));
        }

        children.Add(Button(hosting ? "Resync everyone" : "Request resync", new Vector2(-HalfX, RowY(row)), HalfWidth, Resync));
        children.Add(Button(hosting ? "Close the world" : "Leave the world", new Vector2(HalfX, RowY(row++)), HalfWidth, EndSession));

        var heading = RowY(row);

        children.Add(Note("Players", heading, 22f, "PlayersHeading"));
        children.Add(PlayerList(hosting, heading));

        return Body(children);
    }

    private static void Resync()
    {
        if (Main.Server.IsRunning)
            Main.Server.ReSyncManager.SynchronizeAll();
        else
            Main.Server.ReSyncManager.RequestResync();
    }

    private void EndSession()
    {
        if (Main.Server.IsRunning)
        {
            MultiplayerSession.StopHosting();

            openTab = TabHost;
        }
        else
        {
            MultiplayerSession.Leave();
        }

        Redraw();
    }

    [HideFromIl2Cpp]
    private List<UIBlueprint> JoinCodeRow(float y)
    {
        if (string.IsNullOrWhiteSpace(MultiplayerSession.JoinCode))
            return [Note(MultiplayerSession.Direct ?
                "Players have to join with your IP and port" :
                "No join code for this world - players have to join with your IP and port", y, 20f, "NoJoinCode")];

        return
        [
            new TextUIBlueprintV01
            {
                Name = "JoinCode",
                Size = new Vector2(HalfWidth, RowHeight),
                Position = new Vector2(-HalfX, y),
                TextContent = Main.StreamerMode ? "Join code: streamer mode" : $"Join code: {MultiplayerSession.JoinCode}",
                DisableAutoTranslation = true,
                Alignment = TextAlignmentOptions.Right,
                FontSize = 24,
                Color = UIColor.TextGeneral,
                Margins = new Vector4(0, 0, 24, 0)
            },

            CopyButton("CopyJoinCode", "Copy join code", new Vector2(HalfX, y), HalfWidth, () => MultiplayerSession.JoinCode)
        ];
    }

    [HideFromIl2Cpp]
    private UIBlueprint PlayerList(bool hosting, float headingY)
    {
        var rows = new List<UIBlueprint>();

        foreach (var player in PlayerManager.GetAllPlayers())
        {
            var id = player.PlayerId;

            // The local player is in this list too
            if (string.Equals(id, LocalID, StringComparison.Ordinal)) continue;

            var name = Short(string.IsNullOrEmpty(player.Username) ? id : player.Username);
            var muted = VoiceSettings.IsMuted(id);

            var shift = hosting ? 0f : 96f;

            var row = new List<UIBlueprint>
            {
                new TextUIBlueprintV01
                {
                    Name = "PlayerName",
                    Size = new Vector2(400, RowHeight),
                    Position = new Vector2(-300, 0),
                    TextContent = VoiceManager.IsSpeaking(id) ? $"<color=#8CE05A>{name}</color>" : name,
                    DisableAutoTranslation = true,
                    Alignment = TextAlignmentOptions.Left,
                    FontSize = 24,
                    Color = UIColor.TextGeneral,
                    Margins = new Vector4(24, 0, 0, 0)
                },

                Button("-", new Vector2(125f + shift, 0), 50f, () => Louder(id, -0.1f), false, 22f, RowHeight - 10f),

                new TextUIBlueprintV01
                {
                    Name = "Volume",
                    Size = new Vector2(70, RowHeight),
                    Position = new Vector2(190f + shift, 0),
                    TextContent = muted ? "-" : $"{VoiceSettings.VolumeOf(id) * 100f:0}%",
                    DisableAutoTranslation = true,
                    Alignment = TextAlignmentOptions.Center,
                    FontSize = 20,
                    Color = UIColor.TextGeneral
                },

                Button("+", new Vector2(255f + shift, 0), 50f, () => Louder(id, 0.1f), false, 22f, RowHeight - 10f),

                Button(muted ? "Muted" : "Mute", new Vector2(339f + shift, 0), 110f,
                    () => { VoiceSettings.ToggleMuted(id); Redraw(); }, muted, 20f, RowHeight - 10f)
            };

            if (Net.Badges.Of(id).Length > 0)
            {
                row.Add(new TextUIBlueprintV01
                {
                    Name = "Badge_" + id,
                    Size = new Vector2(200, RowHeight),
                    Position = new Vector2(-15f + shift, 0),
                    TextContent = Net.Badges.Styled(Net.Badges.Of(id)),
                    DisableAutoTranslation = true,
                    Alignment = TextAlignmentOptions.Center,
                    FontSize = 20,
                    Color = UIColor.TextGeneral
                });
            }

            if (hosting)
            {
                var confirming = string.Equals(kickConfirming, id, StringComparison.Ordinal);

                row.Add(new ButtonUIBlueprintV01
                {
                    Name = "Kick",
                    Size = new Vector2(86, RowHeight - 10f),
                    Position = new Vector2(447, 0),
                    CornerRadius = 20,
                    Color = confirming ? UIColor.TextWarning : UIColor.Badge,
                    OnClick = (Action)(() =>
                    {
                        if (!confirming)
                        {
                            kickConfirming = id;
                            Redraw();
                            return;
                        }

                        kickConfirming = null;
                        Main.Server.Kick(id, "The host removed you from the world");
                        Redraw();
                    }),
                    Children = [Caption(confirming ? "Sure?" : "Kick", 20f, TextAlignmentOptions.Center)]
                });
            }

            rows.Add(new PanelUIBlueprintV01
            {
                Name = "PlayerRow",
                Color = UIColor.Badge,
                CornerRadius = 16,
                Size = new Vector2(GridRowWidth, RowHeight),
                Children = row
            });
        }

        if (rows.Count == 0)
            rows.Add(Note("Nobody else is connected to this world yet", 0, 22f, "NoPlayers"));

        var (y, height) = GridBelow(headingY);

        return new GridScrollUIBlueprintV01
        {
            Name = "Players",
            Size = new Vector2(1060, height),
            Position = new Vector2(0, y),
            CellSize = new Vector2(GridRowWidth, RowHeight),
            Spacing = new Vector2(0f, 8f),
            Constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount,
            ConstraintCount = 1,
            CornerRadius = 10,
            Children = rows
        };
    }

    private static string Short(string name)
    {
        var plain = System.Text.RegularExpressions.Regex.Replace(name, "<[^>]*>", string.Empty);

        if (plain.Length <= 22) return name;

        var open = System.Text.RegularExpressions.Regex.Match(name, "^<color=[^>]*>");

        var cut = $"{plain[..21]}...";

        return open.Success ? $"{open.Value}{cut}</color>" : cut;
    }

    private void Louder(string playerId, float step)
    {
        VoiceSettings.SetVolume(playerId, VoiceSettings.VolumeOf(playerId) + step);
        Redraw();
    }

    #endregion

    #region Voice and keys

    [HideFromIl2Cpp]
    private UIBlueprint VoiceTab()
    {
        var children = new List<UIBlueprint>();

        children.AddRange(Pair(
            "Voice chat", Main.VoiceEnabled, () => { Main.StoreConfigValue("voice_enabled", !Main.VoiceEnabled); Redraw(); },
            "Talk indicator", Main.VoiceIndicatorShown, () => { Main.StoreConfigValue("voice_indicator", !Main.VoiceIndicatorShown); Redraw(); },
            RowY(0)));

        children.AddRange(Modes(RowY(1), Main.VoiceOpenMic ? 1 : 0,
            index => { Main.StoreConfigValue("voice_open_mic", index == 1); Redraw(); },
            "Push to talk", "Open microphone"));

        if (Main.VoiceOpenMic)
        {
            children.AddRange(Stepper("Opens at", RowY(2), $"{Main.VoiceThreshold * 100f:0}%",
                () => Nudge("voice_threshold", Main.VoiceThreshold, -0.01f, 0f, 0.5f),
                () => Nudge("voice_threshold", Main.VoiceThreshold, 0.01f, 0f, 0.5f)));
        }
        else
        {
            children.AddRange(Chooser("Push to talk key", RowY(2), ModKeys.Caption(ModKeys.PushToTalkId),
                () => Rebind(ModKeys.PushToTalkId)));
        }

        children.AddRange(Chooser("Microphone", RowY(3), DeviceCaption(), NextDevice));

        children.AddRange(Stepper("Microphone level", RowY(4), $"{Main.VoiceInputGain:0.0}x",
            () => Nudge("voice_input_gain", Main.VoiceInputGain, -0.1f, 0.5f, 3f),
            () => Nudge("voice_input_gain", Main.VoiceInputGain, 0.1f, 0.5f, 3f)));

        children.AddRange(Stepper("Everyone else", RowY(5), $"{Main.VoiceOutputVolume * 100f:0}%",
            () => Nudge("voice_output_volume", Main.VoiceOutputVolume, -0.1f, 0f, 2f),
            () => Nudge("voice_output_volume", Main.VoiceOutputVolume, 0.1f, 0f, 2f)));

        children.Add(Note(Main.VoiceEnabled
                ? $"{VoiceStatus()}  -  {ModKeys.Caption(ModKeys.SelfMuteId)} mutes your microphone  -  mute others in the world tab"
                : VoiceStatus(),
            RowY(6), 18f, "VoiceHint"));

        return Body(children);
    }

    private void Rebind(string id)
    {
        StarlightKeybindManager.BeginCapture(id);
        Redraw();

        MelonLoader.MelonCoroutines.Start(RedrawWhenBound(id));
    }

    [HideFromIl2Cpp]
    private System.Collections.IEnumerator RedrawWhenBound(string id)
    {
        while (isOpen && string.Equals(StarlightKeybindManager.Capturing?.Id, id, StringComparison.Ordinal))
            yield return null;

        Redraw();
    }

    [HideFromIl2Cpp]
    private UIBlueprint KeysTab()
    {
        var children = new List<UIBlueprint>
        {
            Note("Select a keybind, then press the key you want to bind it to - escape to cancel", RowY(0), 22f, "KeysNote"),
        };

        var ids = ModKeys.All;

        for (var i = 0; i < ids.Length; i++)
        {
            var id = ids[i];

            children.AddRange(Chooser(ModKeys.Name(id), RowY(i + 1), ModKeys.Caption(id), () => Rebind(id)));
        }

        children.Add(Note("Push to talk must be held down, not tapped", RowY(ids.Length + 1), 20f, "KeysHint"));

        return Body(children);
    }

    private void NextDevice()
    {
        var devices = VoiceCapture.Devices();

        if (devices.Length == 0) return;

        var current = Array.IndexOf(devices, Main.VoiceDevice);

        Main.StoreConfigValue("voice_device", devices[(current + 1) % devices.Length]);

        if (VoiceCapture.Running) VoiceCapture.Stop();

        VoiceCapture.Retry();

        Redraw();
    }

    private void Nudge(string key, float current, float step, float minimum, float maximum)
    {
        Main.StoreConfigValue(key, Math.Clamp((float)Math.Round(current + step, 2), minimum, maximum));
        Redraw();
    }

    private static string DeviceCaption()
    {
        var devices = VoiceCapture.Devices();

        if (devices.Length == 0) return "No microphone";

        var chosen = Array.Exists(devices, name => string.Equals(name, Main.VoiceDevice, StringComparison.Ordinal))
            ? Main.VoiceDevice
            : devices[0];

        return chosen.Length > 34 ? $"{chosen[..31]}..." : chosen;
    }

    private static string VoiceStatus()
    {
        if (!Main.VoiceEnabled) return "Voice chat: off";
        if (VoiceCapture.Devices().Length == 0) return "No microphone found";
        if (!InSession) return "Voice chat starts when you enter a multiplayer session";
        if (VoiceSettings.SelfMuted) return "Your microphone is muted";

        return VoiceSettings.Talking
            ? "<color=#8CE05A>Talking</color>"
            : VoiceSettings.Proximity
                ? "Voices chat: proximity"
                : "Voice chat: global";
    }

    #endregion

    #region Setup

    [HideFromIl2Cpp]
    private UIBlueprint SettingsTab()
    {
        var children = new List<UIBlueprint>();

        children.AddRange(Field("Username", RowY(0), usernameInput, value =>
        {
            usernameInput = value;
            Main.StoreConfigValue("username", value.Trim());

            if (!string.IsNullOrWhiteSpace(value) && Main.SetupUI)
                Main.StoreConfigValue("internal_setup_ui_new_new", false);
        }, "Player", HalfWidth, HalfX, _ => ShowPreview()));

        children.AddRange(Field("Name color", RowY(1), usernameColorInput, value =>
        {
            usernameColorInput = value.WithAllWhitespaceStripped().TrimStart('#');
            Main.StoreConfigValue("username_color", usernameColorInput);
        }, "FFFFFF", 340f, 200f, _ => ShowPreview()));

        children.Add(Button("Random", new Vector2(470f, RowY(1)), 180f, () =>
        {
            usernameColorInput = Extensions.RandomHexColor();
            Main.StoreConfigValue("username_color", usernameColorInput);
            Redraw();
        }, false, 22f));

        children.Add(Note(Preview(), RowY(2), 24f, "NamePreview"));

        var guest = Main.Client.IsConnected && !Main.Server.IsRunning;

        children.AddRange(HostOwned("Allow cheats in my world", RowY(3), Main.AllowCheats, guest, () =>
        {
            if (Main.Server.IsRunning)
                SessionSettings.HostSetCheats(!Main.AllowCheats);
            else
                Main.StoreConfigValue("allow_cheats", !Main.AllowCheats);

            Redraw();
        }));

        children.AddRange(HostOwned("Personal upgrades in my world", RowY(4), Main.SeparateUpgrades, guest, () =>
        {
            if (Main.Server.IsRunning)
                SessionSettings.HostSetSeparateUpgrades(!Main.SeparateUpgrades);
            else
                Main.StoreConfigValue("separate_upgrades", !Main.SeparateUpgrades);

            Redraw();
        }));

        children.AddRange(Switch("Disable achievements", RowY(5), Main.DisableAchievements, () =>
        {
            Main.StoreConfigValue("disable_achievements", !Main.DisableAchievements);
            Redraw();
        }));

        children.AddRange(Switch("Streamer mode", RowY(6), Main.StreamerMode, () =>
        {
            Main.StoreConfigValue("streamer_mode", !Main.StreamerMode);
            Redraw();
        }));

        return Body(children);
    }

    [HideFromIl2Cpp]
    private static List<UIBlueprint> HostOwned(string label, float y, bool on, bool guest, SystemAction toggle)
    {
        if (!guest) return Switch(label, y, on, toggle);

        return
        [
            Label(label, y),
            Button("Only the host can change this", new Vector2(HalfX, y), HalfWidth, () => { }, false, 20f, RowHeight, false)
        ];
    }

    private void ShowPreview()
    {
        if (!rendered) return;

        foreach (var text in rendered!.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "NamePreview") text.text = Preview();
        }
    }

    private static string Preview()
    {
        var name = string.IsNullOrWhiteSpace(usernameInput) ? "Player" : usernameInput;

        return Extensions.IsValidHexColor(usernameColorInput)
            ? $"You will show up as: <color=#{usernameColorInput}>{name}</color>"
            : "Name color has to be six hex digits, like FF8800";
    }

    #endregion
}