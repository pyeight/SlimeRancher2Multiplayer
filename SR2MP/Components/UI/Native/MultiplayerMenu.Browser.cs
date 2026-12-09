using Il2CppInterop.Runtime.Attributes;
using Il2CppTMPro;
using Lattice.Online;
using SR2MP.Net;
using SR2MP.Shared.Session;
using SR2MP.Shared.Utils;
using Starlight.UI;
using Starlight.UI.Blueprints;

namespace SR2MP.Components.UI.Native;

internal sealed partial class MultiplayerMenu
{
    private static IReadOnlyList<OnlineSession> browserSessions = Array.Empty<OnlineSession>();
    private static string browserStatus = "Press refresh to browse listed worlds";
    private static bool browserBusy;
    private static DateTime browserStarted = DateTime.MinValue;

    private static OnlineSession? askingPassword;

    /// <summary>
    /// The server browser tab
    /// </summary>
    [HideFromIl2Cpp]
    private UIBlueprint BrowserTab()
    {
        if (askingPassword != null) return PasswordPrompt(askingPassword);

        var children = new List<UIBlueprint>
        {
            Note("Worlds other people listed on the server browser", RowY(0), 26f),

            Button(browserBusy ? "Refreshing..." : "Refresh", new Vector2(-HalfX, RowY(1)), HalfWidth, RefreshBrowser,
                false, 24f, RowHeight, !browserBusy),

            new TextUIBlueprintV01
            {
                Name = "BrowserStatus",
                Size = new Vector2(HalfWidth, RowHeight),
                Position = new Vector2(HalfX, RowY(1)),
                TextContent = browserStatus,
                DisableAutoTranslation = true,
                Alignment = TextAlignmentOptions.Left,
                FontSize = 20,
                Color = UIColor.TextGeneral,
                Margins = new Vector4(24, 0, 0, 0)
            },

            BrowserList(RowY(1))
        };

        return Body(children);
    }

    /// <summary>
    /// Looks for worlds as soon as the tab is opened
    /// </summary>
    private void OpenedBrowser()
    {
        if (browserBusy || (DateTime.UtcNow - browserStarted).TotalSeconds < 5) return;

        RefreshBrowser();
    }

    private void RefreshBrowser()
    {
        if (browserBusy) return;

        browserBusy = true;
        browserStarted = DateTime.UtcNow;
        browserStatus = "Checking the terms...";

        Redraw();

        OnlineGate.Require(LoadBrowser, message =>
        {
            browserBusy = false;
            browserStatus = message;
            Redraw();
        });
    }

    private void LoadBrowser()
    {
        browserStatus = "Searching for worlds...";

        Redraw();

        _ = Task.Run([HideFromIl2Cpp] async () =>
        {
            var directory = OnlineLink.Directory;
            var list = await directory.List();
            var error = directory.LastError;

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                browserBusy = false;

                if (list == null)
                {
                    browserSessions = Array.Empty<OnlineSession>();
                    browserStatus = error.Length > 0 ? error : "The online service could not be reached";
                }
                else
                {
                    browserSessions = list;
                    browserStatus = list.Count == 0
                        ? "Nobody worlds listed right now"
                        : $"{list.Count} {(list.Count == 1 ? "world" : "worlds")}";
                }

                Redraw();
            });
        });
    }

    [HideFromIl2Cpp]
    private UIBlueprint BrowserList(float headingY)
    {
        var rows = new List<UIBlueprint>();
        var canJoin = !MultiplayerSession.Busy && !MultiplayerSession.WaitingForWorld;

        foreach (var session in browserSessions)
        {
            var players = "Player count: " + (session.MaxPlayers > 0 ? $"{session.Players}/{session.MaxPlayers}" : session.Players.ToString());
            var sameGame = string.IsNullOrEmpty(session.GameVersion) || session.GameVersion == BuildInfo.ExactGameVersion;

            rows.Add(new PanelUIBlueprintV01
            {
                Name = "WorldRow",
                Color = UIColor.Badge,
                CornerRadius = 16,
                Size = new Vector2(FullWidth - 56f, RowHeight),
                Children =
                [
                    new TextUIBlueprintV01
                    {
                        Name = "WorldName",
                        Size = new Vector2(440, RowHeight),
                        Position = new Vector2(-282, 0),
                        TextContent = Short(string.IsNullOrEmpty(session.Name) ? "A world" : Sanitize.Name(session.Name, "A world")),
                        DisableAutoTranslation = true,
                        Alignment = TextAlignmentOptions.Left,
                        FontSize = 24,
                        Color = UIColor.TextGeneral,
                        Margins = new Vector4(session.Passworded ? 64 : 24, 0, 0, 0)
                    },

                    session.Passworded ? LockMark() : new PanelUIBlueprintV01 { Name = "NoLock", Size = Vector2.zero, Color = UIColor.None },

                    new TextUIBlueprintV01
                    {
                        Name = "WorldPlayers",
                        Size = new Vector2(200, RowHeight),
                        Position = new Vector2(50, 0),
                        TextContent = players,
                        DisableAutoTranslation = true,
                        Alignment = TextAlignmentOptions.Center,
                        FontSize = 20,
                        Color = UIColor.TextGeneral
                    },

                    new TextUIBlueprintV01
                    {
                        Name = "WorldRoute",
                        Size = new Vector2(190, RowHeight),
                        Position = new Vector2(250, 0),
                        TextContent = !sameGame ? $"game {session.GameVersion}" : session.Reach == "relay" ? "via EU relay" : string.Empty,
                        DisableAutoTranslation = true,
                        Alignment = TextAlignmentOptions.Center,
                        FontSize = 18,
                        Color = !sameGame ? UIColor.TextWarning : UIColor.TextGeneral
                    },

                    Button("Join", new Vector2(430, 0), 150f, () => JoinListed(session), false, 22f, RowHeight - 10f, canJoin && sameGame)
                ]
            });
        }

        if (rows.Count == 0)
            rows.Add(Note(browserBusy ? string.Empty : "No entries to show", 0, 22f, "NoWorlds"));

        var (y, height) = GridBelow(headingY);

        return new GridScrollUIBlueprintV01
        {
            Name = "Worlds",
            Size = new Vector2(FullWidth, height),
            Position = new Vector2(0, y),
            CellSize = new Vector2(FullWidth - 56f, RowHeight),
            Spacing = new Vector2(0f, 8f),
            Constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount,
            ConstraintCount = 1,
            CornerRadius = 10,
            Children = rows
        };
    }

    [HideFromIl2Cpp]
    private void JoinListed(OnlineSession session)
    {
        if (session.Passworded)
        {
            askingPassword = session;
            joinPasswordInput = string.Empty;
            Redraw();

            return;
        }

        MultiplayerSession.JoinListed(session.Id);
        Redraw();
    }

    [HideFromIl2Cpp]
    private UIBlueprint PasswordPrompt(OnlineSession session)
    {
        var name = Short(string.IsNullOrEmpty(session.Name) ? "This world" : session.Name);

        var children = new List<UIBlueprint>
        {
            Note($"{name} requires a password to join", RowY(0), 26f),

            Note(MultiplayerSession.Error.Length > 0 ? MultiplayerSession.Error : "Ask the host to give it to you", RowY(1), 20f,
                "PasswordNote", MultiplayerSession.Error.Length > 0 ? UIColor.TextWarning : UIColor.TextGeneral)
        };

        children.AddRange(MaskedField("Password", RowY(2), () => joinPasswordInput, value => joinPasswordInput = value, "enter the password"));

        children.Add(Button("Join", new Vector2(-HalfX, RowY(3)), HalfWidth, () =>
        {
            MultiplayerSession.JoinListed(session.Id, joinPasswordInput);
            Redraw();
        }, false, 24f, RowHeight, !MultiplayerSession.Busy && !MultiplayerSession.WaitingForWorld));

        children.Add(Button("Back", new Vector2(HalfX, RowY(3)), HalfWidth, () =>
        {
            askingPassword = null;
            Redraw();
        }, false, 24f));

        return Body(children);
    }

    private static Texture2D? lockTexture;

    [HideFromIl2Cpp]
    private static UIBlueprint LockMark() => new TextureUIBlueprintV01
    {
        Name = "PasswordLock",
        Size = new Vector2(30, 30),
        Position = new Vector2(-480, 0),
        Texture = LockTexture(),
        CustomColor = Color.white
    };
    
    // Embedding images? whats that?
    private static Texture2D LockTexture()
    {
        if (lockTexture) return lockTexture!;

        const int n = 32;

        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };

        for (var y = 0; y < n; y++)
        {
            for (var x = 0; x < n; x++)
            {
                var body = x is >= 5 and <= 26 && y is >= 2 and <= 16;
                var hole = Mathf.Sqrt(((x - 15.5f) * (x - 15.5f)) + ((y - 10f) * (y - 10f))) < 2.8f || (x is >= 14 and <= 17 && y is >= 4 and <= 9);

                var radius = Mathf.Sqrt(((x - 15.5f) * (x - 15.5f)) + ((y - 19f) * (y - 19f)));
                var shackle = radius is >= 5f and <= 8f && y >= 19 || (x is >= 8 and <= 10 or >= 21 and <= 23) && y is >= 16 and <= 19;

                texture.SetPixel(x, y, (body && !hole) || shackle ? Color.white : Color.clear);
            }
        }

        texture.Apply();

        lockTexture = texture;

        return texture;
    }
}