using SR2MP.Components.UI;
using SR2MP.Components.UI.Native;
using SR2MP.Shared.Managers;
using SR2MP.Shared.Utils;
using SR2MP.Shared.Voice;
using Starlight.Enums;
using Starlight.Menus;
using Starlight.Storage;

namespace SR2MP.Components.Voice;

[InjectIntoIL]
internal sealed class VoiceRunner : MonoBehaviour
{
    private static bool registered;

    private bool active;

    internal static void Publish()
    {
        if (registered) return;

        registered = true;

        ModKeys.Publish();

        var holder = new GameObject("SR2MPVoiceRunner");

        holder.AddComponent<VoiceRunner>();
        holder.AddComponent<VoiceIndicator>();

        DontDestroyOnLoad(holder);
    }

    internal static LKey PushToTalkKey => ModKeys.KeyOf(ModKeys.PushToTalkId);

    internal static LKey SelfMuteKey => ModKeys.KeyOf(ModKeys.SelfMuteId);

    public void Update()
    {
        if (!VoiceSettings.Available)
        {
            if (active) End();

            return;
        }

        if (!active) Begin();

        if (!VoiceCapture.Running) VoiceCapture.Start();

        VoiceCapture.Pump(!VoiceSettings.SelfMuted && Wants());

        VoiceSettings.Talking = VoiceCapture.Transmitting;
    }

    private void Begin()
    {
        active = true;

        VoiceCapture.Retry();

        if (Main.Server.IsRunning) VoiceSettings.AdoptHostPreference();
    }

    private void End()
    {
        active = false;

        if (VoiceCapture.Running) VoiceCapture.Stop();

        VoiceSettings.Talking = false;
        VoiceSettings.Forget();
        VoiceManager.Clear();
    }

    private static bool Wants()
    {
        if (MultiplayerMenu.IsShown) return false;

        if (Main.VoiceOpenMic) return true;

        if (ChatOverlay.IsTyping || ConsoleOpen) return false;

        var key = PushToTalkKey;

        return key != LKey.None && key.OnKey();
    }

    internal static bool ConsoleOpen
    {
        get
        {
            try
            {
                var console = MenuEUtil.GetMenu<StarlightConsole>();

                return console && console.isOpen;
            }
            catch
            {
                return false;
            }
        }
    }
}