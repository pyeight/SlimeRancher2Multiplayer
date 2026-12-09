using System.Collections.Concurrent;
using Il2CppInterop.Runtime.Attributes;
using SR2MP.Packets;
using SR2MP.Shared.Utils;
using Starlight.Enums;
using Starlight.Storage;

namespace SR2MP.Components.UI;

/// <summary>
/// The in-game chat
/// </summary>
[InjectIntoIL]
internal sealed class ChatOverlay : MonoBehaviour
{
    internal const byte SystemMessageNormal = 0;
    internal const byte SystemMessageConnect = 1;
    internal const byte SystemMessageDisconnect = 2;
    internal const byte SystemMessageClose = 3;

    public static ChatOverlay Instance { get; private set; } = null!;

    private const float Margin = 8f;

    /// <summary>
    /// The left edge of the chat panel
    /// </summary>
    internal static float Left => Margin;

    /// <summary>
    /// The top edge of the chat panel
    /// </summary>
    internal static float Top => (Screen.height / 2f) - 10f;
    
    private const float PanelWidth = 420f;
    private const float PanelHeight = 330f;
    private const float TitleHeight = 20f;
    private const float InputHeight = 26f;
    private const int KeptMessages = 200;
    private const int RememberedIds = 1000;
    private const int MaxLength = 1000;

    private sealed class Line
    {
        public string Text = string.Empty;
    }

    private readonly List<Line> lines = new();
    private readonly ConcurrentQueue<Line> inbox = new();
    private readonly ConcurrentQueue<string> idOrder = new();
    private readonly HashSet<string> ids = new();
    private readonly object idLock = new();

    private bool hidden;
    private bool wasInWorld;
    private bool typing;
    private bool inputDisabled;
    private int typingSince;
    private string draft = string.Empty;

    private void Awake()
    {
        if (Instance)
        {
            SrLogger.LogError("A second chat overlay was created; keeping the first.");
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        StopTyping(false);

        if (Instance == this) Instance = null!;
    }

    private static bool InWorld => ContextShortcuts.inGame;

    internal static bool AMenuIsOpen => MenuEUtil.isAnyMenuOpen || MenuEUtil.isAnyPopUpOpen;

    internal static bool GamePaused
    {
        get
        {
            try
            {
                return GameContext.Instance.InputDirector._paused.Map.enabled;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Whether the game's own HUD is switched off
    /// </summary>
    internal static bool HudHidden
    {
        get
        {
            try
            {
                var scene = SceneContext.Instance;

                return scene && !scene.HudVisible.Value;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Whether a message is being written right now
    /// </summary>
    internal static bool IsTyping => Instance && Instance.typing;

    private static bool InSession => Main.Server.IsRunning || Main.Client.IsConnected;

    private bool Blocked => !InSession || hidden || HudHidden || AMenuIsOpen || GamePaused;

    private void Update()
    {
        var inWorld = InWorld;

        if (inWorld && !wasInWorld)
        {
            hidden = false;
            ClearChatMessages();
            RegisterSystemMessage("Welcome to Ranching Together!", $"WELCOME_{DateTimeOffset.UtcNow.Ticks}", SystemMessageNormal);
        }
        else if (!inWorld && wasInWorld)
        {
            StopTyping(false);
        }

        wasInWorld = inWorld;

        if (!inWorld) return;

        if (typing && Blocked) StopTyping(false);

        if (!typing && inputDisabled) GiveControlsBack();

        if (typing)
        {
            if (KeyCode.Return.OnKeyDown() || KeyCode.KeypadEnter.OnKeyDown()) StopTyping(true);
            else if (KeyCode.Escape.OnKeyDown()) StopTyping(false);
        }
        else if (OpenPressed() && !Blocked)
        {
            StartTyping();
        }
    }

    private static bool OpenPressed()
    {
        var key = ModKeys.KeyOf(ModKeys.ChatOpenId);

        if (key == LKey.None) return false;

        return key.OnKeyDown() || (key == LKey.Return && KeyCode.KeypadEnter.OnKeyDown());
    }

    internal void Toggle()
    {
        if (!InSession) return;

        hidden = !hidden;

        if (hidden) StopTyping(false);
    }

    [HideFromIl2Cpp]
    private void StartTyping()
    {
        typing = true;
        typingSince = UnityEngine.Time.frameCount;
        draft = string.Empty;

        TakeControls();
    }

    [HideFromIl2Cpp]
    private void StopTyping(bool send)
    {
        var text = draft.Trim();

        typing = false;
        draft = string.Empty;

        GiveControlsBack();

        if (send && text.Length > 0) Say(text);
    }

    private void TakeControls()
    {
        if (inputDisabled) return;

        try
        {
            GameContext.Instance.InputDirector._mainGame.Map.Disable();
            inputDisabled = true;
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not take the controls for the chat: {ex.Message}");
        }
    }

    private void GiveControlsBack()
    {
        if (!inputDisabled) return;

        inputDisabled = false;

        try
        {
            var input = GameContext.Instance.InputDirector;

            input._mainGame.Map.Enable();
            input.ForceUpdateInputMaps(false);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not give the controls back: {ex.Message}");
        }
    }

    [HideFromIl2Cpp]
    private static void Say(string text)
    {
        var id = $"{Main.Username}_{text.GetHashCode()}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        Instance.RegisterChatMessage(text, Main.Username, id);

        Main.SendToAllOrServer(new ChatMessagePacket
        {
            Message = text,
            Username = Main.Username,
            MessageID = id,
            MessageType = SystemMessageNormal
        });
    }

    public void RegisterChatMessage(string message, string playerName, string messageId)
        => Accept(messageId, $"[{Clock()}] {playerName}: {message.Trim()}");

    public void RegisterSystemMessage(string message, string messageId, byte type)
    {
        var color = type switch
        {
            SystemMessageConnect => "#00FF00",
            SystemMessageDisconnect => "#FFA500",
            SystemMessageClose => "#FF0000",
            _ => "#4D95CB"
        };

        Accept(messageId, $"<color={color}>[{Clock()}] SYSTEM: {message.Trim()}</color>");
    }

    private static string Clock() => DateTime.Now.ToString("HH:mm:ss");

    [HideFromIl2Cpp]
    private void Accept(string messageId, string text)
    {
        lock (idLock)
        {
            if (!ids.Add(messageId)) return;

            idOrder.Enqueue(messageId);

            while (ids.Count > RememberedIds && idOrder.TryDequeue(out var oldest))
                ids.Remove(oldest);
        }

        inbox.Enqueue(new Line { Text = text });
    }

    public void ClearChatMessages()
    {
        lines.Clear();

        while (inbox.TryDequeue(out _)) { }

        lock (idLock)
        {
            ids.Clear();

            while (idOrder.TryDequeue(out _)) { }
        }
    }

    private void OnGUI()
    {
        if (!InWorld || Blocked) return;

        while (inbox.TryDequeue(out var line))
        {
            lines.Add(line);

            if (lines.Count > KeptMessages) lines.RemoveAt(0);
        }

        var label = GUI.skin.label;

        label.richText = true;

        var area = new Rect(Left, Top, PanelWidth, PanelHeight);

        var key = ModKeys.KeyOf(ModKeys.ChatToggleId);

        GUI.Box(area, key == LKey.None ? "Chat" : $"Chat ({key} to hide)");

        var inner = new Rect(area.x + 4f, area.y + TitleHeight, area.width - 8f, area.height - TitleHeight - InputHeight - 8f);

        var y = inner.yMax;

        for (var i = lines.Count - 1; i >= 0; i--)
        {
            var height = label.CalcHeight(new GUIContent(lines[i].Text), inner.width);

            y -= height;

            if (y < inner.y) break;

            var plain = System.Text.RegularExpressions.Regex.Replace(lines[i].Text, "<color=[^>]*>|</color>", string.Empty);
            var before = GUI.contentColor;

            GUI.contentColor = Color.black;
            GUI.Label(new Rect(inner.x + 1f, y + 1f, inner.width, height), plain);
            GUI.contentColor = before;

            GUI.Label(new Rect(inner.x, y, inner.width, height), lines[i].Text);
        }

        var input = new Rect(area.x + 4f, area.yMax - InputHeight - 4f, area.width - 8f, InputHeight);

        GUI.Box(input, typing ? draft + (UnityEngine.Time.unscaledTime % 1f < 0.5f ? "|" : " ") : Hint());

        if (typing) Listen();
    }

    [HideFromIl2Cpp]
    private void Listen()
    {
        var current = Event.current;

        if (current.type != EventType.KeyDown) return;

        switch (current.keyCode)
        {
            case KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Escape:
                current.Use();

                return;

            case KeyCode.Backspace:
                if (draft.Length > 0) draft = draft.Substring(0, draft.Length - 1);

                current.Use();

                return;

            case KeyCode.V when current.control:
                draft = Clip(draft + GUIUtility.systemCopyBuffer);
                current.Use();

                return;
        }

        if (current.character == '\0' || char.IsControl(current.character)) return;

        draft = Clip(draft + current.character);
        current.Use();
    }

    private static string Hint()
    {
        var key = ModKeys.KeyOf(ModKeys.ChatOpenId);

        return key == LKey.None ? "Bind a key to write in the chat" : $"Press {key} to chat";
    }

    private static string Clip(string text) => text.Length > MaxLength ? text.Substring(0, MaxLength) : text;
}