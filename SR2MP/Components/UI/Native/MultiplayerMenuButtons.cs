using Il2CppMonomiPark.SlimeRancher.UI.Pause.Model;
using Il2CppMonomiPark.SlimeRancher.UI.Pause;
using SR2MP.Shared.Utils;
using Starlight.Buttons;
using Starlight.Enums;
using Starlight.Managers;
using SystemAction = System.Action;

namespace SR2MP.Components.UI.Native;

/// <summary>
/// All the ways into the multiplayer screen
/// </summary>
internal static class MultiplayerMenuButtons
{
    private const string LabelKey = "sr2mp.menu.multiplayer";

    private const int MainMenuIndex = 2;
    private const int PauseMenuIndex = 1;

    private static bool added;
    private static UnityEngine.Localization.LocalizedString? label;
    private static Sprite? icon;

    internal static void Publish()
    {
        if (added) return;
        added = true;

        try
        {
            label = LanguageEUtil.AddTranslation("Multiplayer", LabelKey, "UI");
            icon = Icon();

            _ = new CustomMainMenuButton(label, icon, MainMenuIndex, Open);
            _ = new CustomPauseMenuButton(label, PauseMenuIndex, Open);
            _ = new StarlightCheatMenuButton("Player inventories", OpenItems);

            StarlightKeybindManager.Register(ModKeys.MenuId, "Multiplayer screen", LKey.F4,
                () => MenuEUtil.GetMenu<MultiplayerMenu>()?.Open(), ModKeys.Owner, inGameOnly: false);
        }
        catch (Exception ex)
        {
            SrLogger.LogError($"Could not add the multiplayer menu buttons: {ex}");
            added = false;
        }
    }

    /// <summary>
    /// Puts the mod's icon on its pause menu entry
    /// </summary>
    internal static void Decorate(PauseMenuButton entry, IMenuLabelItem data)
    {
        if (icon == null || label == null || data.Label?.Pointer != label.Pointer) return;

        var image = entry._icon;

        if (image == null) return;

        image.sprite = icon;
        image.enabled = true;
        image.gameObject.SetActive(true);
    }

    private static SystemAction Open => (SystemAction)(() => MenuEUtil.GetMenu<MultiplayerMenu>()?.Open());

    private static SystemAction OpenItems => (SystemAction)(() =>
    {
        MenuEUtil.CloseOpenMenu();
        MultiplayerMenu.OpenOn(MultiplayerMenu.TabItems);
    });

    private static Sprite? Icon() =>
        EmbeddedResourceEUtil.LoadSprite("Assets.PlayerMarker.png").CopyWithoutMipmaps();
}