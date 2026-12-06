using SR2MP.Components.UI;
using SR2MP.Shared.Voice;
using Starlight.Enums;
using Starlight.Managers;

namespace SR2MP.Shared.Utils;
// TODO: wrong namespace

internal static class ModKeys
{
    internal const string Owner = "Ranching Together";

    /// <summary>
    /// Registered by the multiplayer screen itself, which is what the key opens
    /// </summary>
    internal const string MenuId = "sr2mp.menu";
    internal const string ChatOpenId = "sr2mp.chat.open";
    internal const string ChatToggleId = "sr2mp.chat.toggle";
    internal const string PushToTalkId = "sr2mp.voice.pushtotalk";
    internal const string SelfMuteId = "sr2mp.voice.selfmute";

    private static bool published;

    internal static void Publish()
    {
        if (published) return;

        published = true;

        StarlightKeybindManager.Register(ChatOpenId, "Write in the chat", LKey.Return, () => { }, Owner);

        StarlightKeybindManager.Register(ChatToggleId, "Show or hide the chat", LKey.F5,
            () => { if (ChatOverlay.Instance && !ChatOverlay.IsTyping) ChatOverlay.Instance.Toggle(); }, Owner);

        StarlightKeybindManager.Register(PushToTalkId, "Push to talk", LKey.V, () => { }, Owner);

        StarlightKeybindManager.Register(SelfMuteId, "Mute my microphone", LKey.N,
            () => { if (!ChatOverlay.IsTyping) VoiceSettings.ToggleSelfMute(); }, Owner);
    }

    /// <summary>
    /// What an action is on now, or None when it has been unbound
    /// </summary>
    internal static LKey KeyOf(string id) => StarlightKeybindManager.KeyOf(StarlightKeybindManager.Find(id));

    /// <summary>
    /// What to show on a rebind button
    /// </summary>
    internal static string Caption(string id)
    {
        if (string.Equals(StarlightKeybindManager.Capturing?.Id, id, StringComparison.Ordinal))
            return "Press a key...";

        var key = KeyOf(id);

        return key == LKey.None ? "Unbound" : key.ToString();
    }

    internal static string Name(string id) => StarlightKeybindManager.Find(id)?.Name ?? id;

    /// <summary>
    /// The ids this mod owns
    /// </summary>
    /// <remarks> The order they are showed in the menu </remarks>
    internal static string[] All => [MenuId, ChatOpenId, ChatToggleId, SelfMuteId, PushToTalkId];
}