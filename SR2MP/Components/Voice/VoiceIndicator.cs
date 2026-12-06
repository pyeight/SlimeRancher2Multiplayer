using SR2MP.Components.UI;
using SR2MP.Components.UI.Native;
using SR2MP.Shared.Voice;
using Starlight.Enums;
using Starlight.Storage;
using HudUI = Il2CppMonomiPark.SlimeRancher.UI.HudUI;

namespace SR2MP.Components.Voice;

/// <summary>
/// The microphone indicator
/// </summary>
[InjectIntoIL]
internal sealed class VoiceIndicator : MonoBehaviour
{
    private static readonly Color Live = new(0.55f, 0.88f, 0.35f);
    private static readonly Color Idle = new(0.78f, 0.78f, 0.78f);
    private static readonly Color Muted = new(0.95f, 0.35f, 0.30f);
    private static readonly Color Off = new(0.5f, 0.5f, 0.5f);

    private bool hudVisible;

    private GUIStyle? style;

    public void Update() => hudVisible = HudShown();

    public void OnGUI()
    {
        if (!Main.VoiceEnabled || !Main.VoiceIndicatorShown || !hudVisible || ChatOverlay.HudHidden || !InSession || VoiceRunner.ConsoleOpen || MultiplayerMenu.IsShown) return;

        var (text, color) = State();

        style ??= new GUIStyle { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

        var width = Math.Max(150f, text.Length * 10.5f + 42f);
        var box = new Rect(ChatOverlay.Left, ChatOverlay.Top - 40f, width, 32f);

        var previous = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);

        GUI.color = color;
        GUI.DrawTexture(new Rect(box.x + 10f, box.y + 10f, 12f, 12f), Texture2D.whiteTexture);

        style.normal.textColor = color;
        GUI.color = Color.white;
        GUI.Label(new Rect(box.x + 30f, box.y, box.width - 30f, box.height), text, style);

        GUI.color = previous;
    }

    private static bool InSession => Main.Server.IsRunning || Main.Client.IsConnected;

    private static bool HudShown()
    {
        try
        {
            if (!inGame) return false;

            var hud = HudUI.Instance;

            return hud != null && hud.transform.childCount > 0 && hud.transform.GetChild(0).gameObject.activeInHierarchy;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static (string Text, Color Color) State()
    {
        if (VoiceCapture.Unavailable) return ("No microphone", Off);
        if (VoiceSettings.SelfMuted) return (WithMuteKey("Microphone muted"), Muted);

        if (VoiceSettings.Talking) return ("Talking", Live);

        if (Main.VoiceOpenMic) return (WithMuteKey("Open microphone"), Idle);

        var key = VoiceRunner.PushToTalkKey;

        return (key == LKey.None ? "Push to talk (no key set)" : $"Push to talk ({key})", Idle);
    }

    private static string WithMuteKey(string text)
    {
        var key = VoiceRunner.SelfMuteKey;

        return key == LKey.None ? text : $"{text} ({key})";
    }
}