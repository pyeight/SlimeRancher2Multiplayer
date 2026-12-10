using Il2CppMonomiPark.SlimeRancher.Map;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;
using Il2CppMonomiPark.SlimeRancher.UI;
using Il2CppMonomiPark.SlimeRancher.UI.Map;
using Il2CppTMPro;
using SR2MP.Shared.Managers;
using UnityEngine.UI;

namespace SR2MP.Components.Player;

internal partial class NetworkPlayer : MonoBehaviour
{
    private RadarTrackedPointOfInterest? radarComponent;
    private bool markerVisible;

    private GameObject? compassRender;

    private PlayerMapMarker? mapMarker;
    private PlayerMapMarkerSource? mapMarkerSource;

    internal void SetCompassRenderInstance(GameObject instance)
    {
        if (!instance) return;

        compassRender = instance;

        for (var i = 0; i < 2 && i < instance.transform.childCount; i++)
            ApplyShadow(instance.transform.GetChild(i).GetComponent<TextMeshProUGUI>());
    }

    private static readonly Dictionary<int, Material> ShadowMaterials = new();

    internal static void ApplyShadow(TMP_Text? text)
    {
        if (!text) return;

        try
        {
            var source = text!.fontSharedMaterial ? text.fontSharedMaterial : text.font ? text.font.material : null;

            if (!source) return;

            if (ShadowMaterials.TryGetValue(source!.GetInstanceID(), out var known) && known)
            {
                text.fontSharedMaterial = known;
                return;
            }

            var material = new Material(source);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.2f);
            material.SetColor("_OutlineColor", Color.black);

            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
            material.SetFloat("_UnderlayOffsetX", 0.6f);
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            material.SetFloat("_UnderlaySoftness", 0.3f);

            ShadowMaterials[source.GetInstanceID()] = material;
            ShadowMaterials[material.GetInstanceID()] = material;

            text.fontSharedMaterial = material;
        }
        catch (Exception ex)
        {
            SrLogger.LogDebug($"Could not shadow a player label: {ex.Message}");
        }
    }

    private void SetupMarker()
    {
        if (IsLocal) return;

        radarComponent = gameObject.AddComponent<RadarTrackedPointOfInterest>();
        radarComponent.enabled = false;
        radarComponent._worldRadarPrefab = null;
        radarComponent._compassRadarPrefab = Instantiate(CompassMarkerPrefab);
        radarComponent._isOptional = false;
        radarComponent._overflowMode = RadarCompassOverflowMode.CLAMP;
        radarComponent._ranchBehaviour = RadarEntryRanchHandling.SHOW_IN_RANCH_AS_WELL;

        SrLogger.LogDebug($"Remote player marker added: {model!.PlayerId}");
    }

    private void RefreshMarker()
    {
        if (radarComponent)
        {
            Destroy(radarComponent);
            radarComponent = null;
        }

        compassRender = null;

        SetupMarker();

        if (model != null)
            SetUsername(model.Username);
    }

    public void CreateMapMarker(MapUI mapUI)
    {
        if (IsLocal) return;

        DestroyMapMarker();

        if (!MarkersByPlayer.ContainsKey(ID))
            MarkersByPlayer[ID] = new();

        try
        {
            var markerPrefab = mapUI._markerPrefabMapping._playerMarkerPrefab;
            if (markerPrefab == null)
            {
                SrLogger.LogWarning($"CreateMapMarker: player marker prefab null for {model?.PlayerId}");
                return;
            }
            
            var container = mapUI._playerMarker != null
                ? mapUI._playerMarker.transform.parent
                : mapUI._mapContainer.transform.parent.FindChild("Markers");

            var markerObj = Instantiate(markerPrefab, container, true);
            markerObj.transform.localScale = Vector3.one;

            mapMarker = markerObj.GetComponent<PlayerMapMarker>();
            if (mapMarker == null)
            {
                SrLogger.LogWarning($"CreateMapMarker: no PlayerMapMarker component on prefab for {model?.PlayerId}");
                Destroy(markerObj);
                return;
            }

            var fader = markerObj.GetComponent<MapFader>();
            if (fader != null)
                fader._targetOpacity = 100;

            mapMarkerSource = new PlayerMapMarkerSource
            {
                _position = transform.position,
                _sceneGroup = ResolveSceneGroup()
            };

            mapMarker.SetSource(mapMarkerSource.Cast<IMapMarkerSource>());

            StyleMapMarker(markerObj);

            MarkersByPlayer[ID].mainMarker = markerObj.transform;

            PositionMapMarker(mapUI);

            SrLogger.LogDebug($"CreateMapMarker: created player marker for {model?.PlayerId}, sceneGroup={model?.SceneGroup}, worldPos={transform.position}");
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"CreateMapMarker failed for {model?.PlayerId}: {ex.Message}");
        }
    }

    private void StyleMapMarker(GameObject obj)
    {
        // var markerColor = RemotePlayerManager.ColorOfPlayer(model!);
        var markerColor = GetUsernameColor(model!.Username);

        var facingFrame = obj.transform.FindChild("FacingFrame");
        if (facingFrame != null)
        {
            var arrow = facingFrame.FindChild("FacingArrow");
            if (arrow != null)
                arrow.GetComponent<Image>().m_Color = markerColor;

            MarkersByPlayer[ID].markerArrow = facingFrame;
        }

        var nameObject = new GameObject("PlayerName");
        
        nameObject.transform.parent = obj.transform;
        nameObject.transform.localPosition = new Vector3(0f, 42f, 0f);
        nameObject.transform.localScale = Vector3.one * 0.6f;

        var nameText = nameObject.AddComponent<TextMeshProUGUI>();

        nameText.SetText(model!.Username);
        nameText.color = Color.white;
        nameText.font = usernameFont;
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.overflowMode = TextOverflowModes.Overflow;
        nameText.enableWordWrapping = false;

        ApplyShadow(nameText);
    }

    private SceneGroup? ResolveSceneGroup()
    {
        var id = model?.SceneGroup ?? -1;
        if (id < 0) return null;

        try
        {
            return NetworkSceneManager.GetSceneGroup(id);
        }
        catch
        {
            return null;
        }
    }

    private void PositionMapMarker(MapUI? mapUI)
    {
        var ui = mapUI ?? ActiveMapUI;
        if (mapMarker == null || ui == null || ui._map == null || mapMarker._rectTransform == null)
            return;

        try
        {
            var sceneGroup = mapMarkerSource?._sceneGroup ?? ResolveSceneGroup();
            var visible = IsOnCurrentMap(ui, sceneGroup);

            if (mapMarker.gameObject.activeSelf != visible)
                mapMarker.gameObject.SetActive(visible);

            if (!visible)
                return;

            var mapPos = ui._map.GetMapPosition(transform.position);
            mapMarker._rectTransform.anchoredPosition = new Vector2(mapPos.x, mapPos.y);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"PositionMapMarker failed for {model?.PlayerId}: {ex.Message}");
        }
    }
    
    private static bool IsOnCurrentMap(MapUI ui, SceneGroup? group)
    {
        if (group == null)
            return false;

        var sceneGroups = ui.CurrentMapDefinition?.RelatedScenes?._gameplaySceneGroups;
        if (sceneGroups == null)
            return false;

        foreach (var sceneGroup in sceneGroups)
        {
            if (sceneGroup != null && sceneGroup.Pointer == group.Pointer)
                return true;
        }

        return false;
    }

    private static Color GetUsernameColor(string username)
    {
        var hex = ExtractUsernameColorHex(username);
        return hex != null && ColorUtility.TryParseHtmlString($"#{hex}", out var color)
            ? color
            : Color.white;
    }
    
    internal void DestroyMapMarker()
    {
        try
        {
            if (mapMarker?.gameObject != null)
                Destroy(mapMarker.gameObject);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"DestroyMapMarker failed for {model?.PlayerId}: {ex.Message}");
        }
        finally
        {
            mapMarker = null;
            mapMarkerSource = null;
        }
    }

    private void FollowPlayerOnMap()
    {
        if (IsLocal)
            return;

        var sameSceneGroup = IsInLocalSceneGroup();

        if (!radarComponent)
        {
            SetupMarker();
            if (model != null)
                SetUsername(model.Username);
        }

        if (radarComponent)
        {
            if (sameSceneGroup && !markerVisible)
            {
                RefreshMarker();
                markerVisible = true;
            }
            else
            {
                radarComponent!.enabled = sameSceneGroup;
                markerVisible = sameSceneGroup;
            }
        }
        
        if (mapMarker != null && mapMarkerSource != null)
        {
            mapMarkerSource._position = transform.position;

            var sceneGroup = ResolveSceneGroup();
            if (sceneGroup != null)
                mapMarkerSource._sceneGroup = sceneGroup;

            PositionMapMarker(null);

            if (MarkersByPlayer.TryGetValue(ID, out var marker) && marker.markerArrow != null)
                marker.markerArrow.eulerAngles = new Vector3(0, 0, -transform.eulerAngles.y);
        }

        if (sameSceneGroup)
            UpdateDistanceLabel();
    }

    private TextMeshProUGUI? GetCompassLabel(int childIndex)
    {
        var target = compassRender ? compassRender : radarComponent?._compassRadarPrefab;
        return target ? target!.transform.GetChild(childIndex).GetComponent<TextMeshProUGUI>() : null;
    }

    private void UpdateDistanceLabel()
    {
        if (!SceneContext.Instance.player || model == null) return;

        var distanceLabel = GetCompassLabel(1);
        if (distanceLabel == null) return;

        var distance = Vector3.Distance(transform.position, SceneContext.Instance.player.transform.position);
        var text = $"({Mathf.RoundToInt(distance)}m)";
        
        // var colorHex = ColorUtility.ToHtmlStringRGB(RemotePlayerManager.ColorOfPlayer(model));
        var colorHex = ExtractUsernameColorHex(model.Username);

        distanceLabel.SetText(colorHex != null ? $"<color=#{colorHex}>{text}</color>" : text);

        PlaceBelowName(distanceLabel);
    }

    private void PlaceBelowName(TextMeshProUGUI distanceLabel)
    {
        var nameLabel = GetCompassLabel(0);
        if (nameLabel == null) return;

        var apart = (nameLabel.preferredHeight * nameLabel.transform.localScale.y
                     + distanceLabel.preferredHeight * distanceLabel.transform.localScale.y) / 2f;

        distanceLabel.transform.localPosition = nameLabel.transform.localPosition + Vector3.down * apart;
    }
    
    private static string? ExtractUsernameColorHex(string username)
    {
        const string tagStart = "<color=#";
        var startIndex = username.IndexOf(tagStart, StringComparison.Ordinal);
        if (startIndex < 0) return null;

        startIndex += tagStart.Length;
        var endIndex = username.IndexOf('>', startIndex);
        return endIndex < 0 ? null : username[startIndex..endIndex];
    }
}