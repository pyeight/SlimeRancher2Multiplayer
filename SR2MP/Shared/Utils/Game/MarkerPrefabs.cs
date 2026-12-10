using Il2CppTMPro;

namespace SR2MP.Shared.Utils;

/// <summary>
/// Marker prefabs for the map & the compass bar 
/// </summary>
internal static class MarkerPrefabs
{
    private const string FontName = "Runsell Type - HemispheresCaps2 (Latin)";
    private const string ArrowSprite = "Assets.PlayerMarker.png";

    /// <summary>
    /// Creates both a compass and a map marker
    /// </summary>
    internal static (GameObject Compass, GameObject Map) Build()
    {
        var compass = new GameObject("PlayerCompassMarker");

        compass.SetActive(false);

        var transform = compass.transform;

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        compass.AddComponent<UnityEngine.UI.Image>().sprite = EmbeddedResourceEUtil.LoadSprite(ArrowSprite).CopyWithoutMipmaps();

        var rect = compass.GetComponent<RectTransform>();

        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(32f, 32f);

        var map = Object.Instantiate(compass);

        map.name = "PlayerMapMarker";

        Label("NameLabel", compass, 40f, 0.585f, null);
        Label("DistanceLabel", compass, 55f, 0.45f, "(0m)");

        Object.DontDestroyOnLoad(compass);

        return (compass, map);
    }

    private static void Label(string name, GameObject parent, float below, float scale, string? text)
    {
        var label = new GameObject(name);

        label.transform.parent = parent.transform;
        label.transform.localPosition = Vector3.down * below;
        label.transform.localScale = Vector3.one * scale;

        var gui = label.AddComponent<TextMeshProUGUI>();

        gui.alignment = TextAlignmentOptions.Center;
        gui.font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(font => font.name == FontName)!;
        gui.overflowMode = TextOverflowModes.Overflow;
        gui.enableWordWrapping = false;

        if (text != null) gui.SetText(text);
    }
}