using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MinimapView : MonoBehaviour
{
    [SerializeField] private MinimapManager _minimapManager;
    [SerializeField] private RectTransform _minimapRoot;
    [SerializeField] private RawImage _rawImage;
    [SerializeField] private RawImage[] _highlightImages = new RawImage[2];
    [SerializeField] private MinimapPathGraphic _pathGraphic;
    [SerializeField] private MinimapObjectMarkersGraphic _markersGraphic;
    [SerializeField] private MinimapObjectIconLayer _objectIconLayer;
    [SerializeField] private RectTransform _controlsRoot;
    [SerializeField] private Toggle _biomeToggle;
    [SerializeField] private TMP_Text _infoText;
    [SerializeField] private Button _routeButton;
    [SerializeField] private Button _clearButton;
    [SerializeField] private Transform _player;
    [SerializeField, Min(100f)] private float _expandedSize = 720f;
    [SerializeField, Min(0.01f)] private float _expandDuration = 0.25f;
    [SerializeField, Min(0.01f)] private float _hoverFadeDuration = 0.16f;
    [SerializeField, Range(0f, 1f)] private float _hoverAlpha = 0.42f;
    [SerializeField] private Color32 _hoverColor = new(255, 255, 255, 255);
    [SerializeField, Min(1f)] private float _minZoom = 1f;
    [SerializeField, Min(1f)] private float _maxZoom = 10f;
    [SerializeField, Min(1.01f)] private float _zoomStep = 1.18f;
    [SerializeField, Min(1f)] private float _collapsedFollowZoom = 4f;
    [SerializeField, Min(1f)] private float _searchZoom = 6f;

    private InputSystem_Actions _inputActions;
    private RectTransform _rawImageRect;
    private Vector2 _collapsedAnchorMin;
    private Vector2 _collapsedAnchorMax;
    private Vector2 _collapsedPivot;
    private Vector2 _collapsedAnchoredPosition;
    private Vector2 _collapsedSizeDelta;
    private int _activeHighlightIndex;
    private int _hoveredRegionId = -1;
    private int? _selectedObjectId;
    private MinimapObjectInfo _selectedObject;
    private bool _isExpanded;
    private bool _hasActiveActivity;
    private bool _blockedPlayerInputs;
    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;
    private FirstPersonPlayerController _playerController;

    private void Awake()
    {
        if (_minimapRoot == null)
            _minimapRoot = transform.parent as RectTransform;

        if (_rawImage != null)
            _rawImageRect = _rawImage.rectTransform;

        ResolveSceneReferences();

        if (_minimapRoot != null)
        {
            _collapsedAnchorMin = _minimapRoot.anchorMin;
            _collapsedAnchorMax = _minimapRoot.anchorMax;
            _collapsedPivot = _minimapRoot.pivot;
            _collapsedAnchoredPosition = _minimapRoot.anchoredPosition;
            _collapsedSizeDelta = _minimapRoot.sizeDelta;
        }
    }

    private void OnEnable()
    {
        if (_minimapManager == null)
            _minimapManager = MinimapManager.Instance;

        if (_rawImage != null)
            _rawImageRect = _rawImage.rectTransform;

        ResolveSceneReferences();
        SetControlsVisible(false);

        if (_minimapManager != null)
        {
            _minimapManager.OnTextureReady.AddListener(SetTexture);

            if (_markersGraphic != null)
                _markersGraphic.Bind(_minimapManager);

            if (_objectIconLayer != null)
                _objectIconLayer.Bind(_minimapManager, OnObjectIconClicked);

            if (_minimapManager.CurrentTexture != null)
                SetTexture(_minimapManager.CurrentTexture);

            _minimapManager.OnRouteTargetChanged.AddListener(OnRouteTargetChanged);

            if (_minimapManager.RouteTargetObject != null)
                SelectObject(_minimapManager.RouteTargetObject, false);
            else if (_minimapManager.RouteTargetObjectId.HasValue)
                SelectObject(_minimapManager.RouteTargetObjectId.Value, _minimapManager.RouteTargetFeatureType, false);
        }

        if (_biomeToggle != null)
            _biomeToggle.onValueChanged.AddListener(OnBiomeToggleChanged);

        if (_routeButton != null)
            _routeButton.onClick.AddListener(OnRouteButtonClicked);

        if (_clearButton != null)
            _clearButton.onClick.AddListener(OnClearButtonClicked);

        GameLocalization.LanguageChanged += OnLanguageChanged;

        SetRouteButtonVisible(false);
        SetClearButtonVisible(false);

        _inputActions ??= new InputSystem_Actions();
        _inputActions.Player.Enable();
        _inputActions.UI.Enable();
        _inputActions.Player.ToggleMap.performed += OnToggleMap;
        _inputActions.UI.ScrollWheel.performed += OnScrollWheel;
    }

    private void OnDisable()
    {
        if (_minimapManager != null)
        {
            _minimapManager.OnTextureReady.RemoveListener(SetTexture);
            _minimapManager.OnRouteTargetChanged.RemoveListener(OnRouteTargetChanged);
        }

        if (_biomeToggle != null)
            _biomeToggle.onValueChanged.RemoveListener(OnBiomeToggleChanged);

        if (_routeButton != null)
            _routeButton.onClick.RemoveListener(OnRouteButtonClicked);

        if (_clearButton != null)
            _clearButton.onClick.RemoveListener(OnClearButtonClicked);

        GameLocalization.LanguageChanged -= OnLanguageChanged;

        if (_inputActions != null)
        {
            _inputActions.Player.ToggleMap.performed -= OnToggleMap;
            _inputActions.UI.ScrollWheel.performed -= OnScrollWheel;
            _inputActions.Player.Disable();
            _inputActions.UI.Disable();
        }

        if (_isExpanded)
        {
            UnblockPlayerInputs();
            ReleaseActivity();
            _isExpanded = false;
        }

        KillTweens();
    }

    private void OnDestroy()
    {
        _inputActions?.Disable();
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private void Update()
    {
        if (_minimapManager == null || _rawImageRect == null || _rawImage == null)
            return;

        ResolvePlayer();

        if (!_isExpanded && _player != null)
            CenterMapOn(_minimapManager.WorldToNormalizedMapPoint(_player.position), _collapsedFollowZoom);

        SyncHighlightUvRect();
        SyncPathUvRect();
        UpdateMarkers();
        UpdatePath();

        if (_isExpanded)
            UpdateCursorHover(_inputActions.UI.Point.ReadValue<Vector2>());
    }

    private void SetTexture(Texture2D texture)
    {
        if (_rawImage != null)
            _rawImage.texture = texture;

        if (_markersGraphic != null)
            _markersGraphic.SetVerticesDirty();

        if (_objectIconLayer != null)
            _objectIconLayer.SetView(_rawImage.uvRect, _selectedObjectId);
    }

    private void OnToggleMap(InputAction.CallbackContext context)
    {
        SetExpanded(!_isExpanded);
    }

    private void OnScrollWheel(InputAction.CallbackContext context)
    {
        if (!_isExpanded || _rawImage == null || _rawImageRect == null)
            return;

        var scroll = context.ReadValue<Vector2>().y;

        if (Mathf.Abs(scroll) <= Mathf.Epsilon)
            return;

        ZoomAt(_inputActions.UI.Point.ReadValue<Vector2>(), scroll);
    }

    private void SetExpanded(bool isExpanded)
    {
        if (_minimapRoot == null || _isExpanded == isExpanded)
            return;

        if (isExpanded && !PlayerActivityManager.Instance.TryActivate(PlayerActivityKind.Minimap, this))
            return;

        _isExpanded = isExpanded;
        _minimapRoot.DOKill();
        SetControlsVisible(_isExpanded);

        if (_isExpanded)
        {
            _hasActiveActivity = true;
            BlockPlayerInputs();
            SetMapUvRect(new Rect(0f, 0f, 1f, 1f));

            _minimapRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _minimapRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _minimapRoot.pivot = new Vector2(0.5f, 0.5f);
            _minimapRoot.SetAsLastSibling();

            DOTween.Sequence()
                .SetTarget(_minimapRoot)
                .Join(_minimapRoot.DOAnchorPos(Vector2.zero, _expandDuration))
                .Join(_minimapRoot.DOSizeDelta(new Vector2(_expandedSize, _expandedSize), _expandDuration))
                .SetEase(Ease.OutCubic);

            return;
        }

        SetHoveredRegion(-1);
        UnblockPlayerInputs();
        ReleaseActivity();
        _minimapRoot.anchorMin = _collapsedAnchorMin;
        _minimapRoot.anchorMax = _collapsedAnchorMax;
        _minimapRoot.pivot = _collapsedPivot;

        DOTween.Sequence()
            .SetTarget(_minimapRoot)
            .Join(_minimapRoot.DOAnchorPos(_collapsedAnchoredPosition, _expandDuration))
            .Join(_minimapRoot.DOSizeDelta(_collapsedSizeDelta, _expandDuration))
            .SetEase(Ease.OutCubic);
    }

    private void UpdateCursorHover(Vector2 screenPosition)
    {
        if (!TryGetNormalizedMapPoint(screenPosition, out var normalizedMapPoint))
        {
            SetHoveredRegion(-1);
            return;
        }

        if (_minimapManager.TryGetRegionId(normalizedMapPoint, out var regionId))
            SetHoveredRegion(regionId);
        else
            SetHoveredRegion(-1);
    }

    private bool TryGetNormalizedMapPoint(Vector2 screenPosition, out Vector2 normalizedMapPoint)
    {
        normalizedMapPoint = default;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rawImageRect, screenPosition, null, out var localPoint))
            return false;

        if (!TryGetLocalNormalizedPoint(localPoint, out var localNormalizedPoint))
            return false;

        var uvRect = _rawImage.uvRect;
        normalizedMapPoint = new Vector2(
            uvRect.x + localNormalizedPoint.x * uvRect.width,
            uvRect.y + localNormalizedPoint.y * uvRect.height
        );

        return normalizedMapPoint.x >= 0f &&
               normalizedMapPoint.x <= 1f &&
               normalizedMapPoint.y >= 0f &&
               normalizedMapPoint.y <= 1f;
    }

    private bool TryGetLocalNormalizedPoint(Vector2 localPoint, out Vector2 localNormalizedPoint)
    {
        localNormalizedPoint = default;
        var rect = _rawImageRect.rect;

        if (!rect.Contains(localPoint))
            return false;

        localNormalizedPoint = new Vector2(
            Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x),
            Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y)
        );

        return true;
    }

    private void ZoomAt(Vector2 screenPosition, float scroll)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rawImageRect, screenPosition, null, out var localPoint))
            return;

        if (!TryGetLocalNormalizedPoint(localPoint, out var localNormalizedPoint))
            return;

        var currentUvRect = _rawImage.uvRect;
        var mapPointBeforeZoom = new Vector2(
            currentUvRect.x + localNormalizedPoint.x * currentUvRect.width,
            currentUvRect.y + localNormalizedPoint.y * currentUvRect.height
        );
        var currentZoom = 1f / Mathf.Max(currentUvRect.width, 0.0001f);
        var scrollSteps = scroll / 120f;
        var zoomMultiplier = Mathf.Pow(_zoomStep, scrollSteps);
        var targetZoom = Mathf.Clamp(currentZoom * zoomMultiplier, _minZoom, Mathf.Max(_minZoom, _maxZoom));
        var targetSize = 1f / targetZoom;

        SetMapUvRect(new Rect(
            Mathf.Clamp(mapPointBeforeZoom.x - localNormalizedPoint.x * targetSize, 0f, 1f - targetSize),
            Mathf.Clamp(mapPointBeforeZoom.y - localNormalizedPoint.y * targetSize, 0f, 1f - targetSize),
            targetSize,
            targetSize
        ));
    }

    private void CenterMapOn(Vector2 normalizedPoint, float zoom)
    {
        var targetZoom = Mathf.Clamp(zoom, _minZoom, Mathf.Max(_minZoom, _maxZoom));
        var targetSize = 1f / targetZoom;
        SetMapUvRect(new Rect(
            Mathf.Clamp(normalizedPoint.x - targetSize * 0.5f, 0f, 1f - targetSize),
            Mathf.Clamp(normalizedPoint.y - targetSize * 0.5f, 0f, 1f - targetSize),
            targetSize,
            targetSize
        ));
    }

    private void SetMapUvRect(Rect uvRect)
    {
        if (_rawImage == null)
            return;

        _rawImage.uvRect = uvRect;
        SyncHighlightUvRect();
        SyncPathUvRect();
        UpdateMarkers();
    }

    private void SetHoveredRegion(int regionId)
    {
        if (_hoveredRegionId == regionId)
            return;

        _hoveredRegionId = regionId;

        if (regionId < 0)
        {
            FadeHighlight(GetHighlightImage(0), 0f);
            FadeHighlight(GetHighlightImage(1), 0f);
            return;
        }

        var nextHighlightIndex = 1 - _activeHighlightIndex;
        var nextHighlight = GetHighlightImage(nextHighlightIndex);
        var previousHighlight = GetHighlightImage(_activeHighlightIndex);

        if (nextHighlight == null)
            return;

        nextHighlight.texture = _minimapManager.GetRegionHighlightTexture(regionId, _hoverColor);
        SetAlpha(nextHighlight, 0f);
        FadeHighlight(nextHighlight, _hoverAlpha);
        FadeHighlight(previousHighlight, 0f);
        _activeHighlightIndex = nextHighlightIndex;
    }

    private void OnBiomeToggleChanged(bool isBiomeMode)
    {
        if (_minimapManager == null || _rawImage == null)
            return;

        _minimapManager.SetBaseMapMode(isBiomeMode ? MinimapBaseMapMode.Biomes : MinimapBaseMapMode.Regions);
        _rawImage.texture = _minimapManager.CurrentTexture;
    }

    private void OnRouteTargetChanged(int? stableId)
    {
        if (_minimapManager != null && _minimapManager.RouteTargetObject != null)
        {
            SelectObject(_minimapManager.RouteTargetObject, false);
            UpdatePath();
        }
        else if (stableId.HasValue)
        {
            SelectObject(stableId.Value, _minimapManager.RouteTargetFeatureType, false);
            UpdatePath();
        }
        else
        {
            UpdatePath();
        }
    }

    private void SelectObject(int stableId, bool centerOnObject)
    {
        SelectObject(stableId, null, centerOnObject);
    }

    private void SelectObject(int stableId, System.Type featureType, bool centerOnObject)
    {
        MinimapObjectInfo info = null;
        var found = _minimapManager != null &&
                    (featureType == null
                        ? _minimapManager.TryGetObject(stableId, out info)
                        : _minimapManager.TryGetObject(stableId, featureType, out info));

        if (!found)
        {
            _selectedObjectId = null;
            _selectedObject = null;
            SetInfoText("ID not found");
            SetRouteButtonVisible(false);
            SetClearButtonVisible(false);
            UpdateMarkers();
            return;
        }

        SelectObject(info, centerOnObject);
    }

    private void SelectObject(MinimapObjectInfo info, bool centerOnObject)
    {
        if (info == null)
        {
            _selectedObjectId = null;
            _selectedObject = null;
            SetInfoText("ID not found");
            SetRouteButtonVisible(false);
            SetClearButtonVisible(false);
            UpdateMarkers();
            return;
        }

        _selectedObjectId = info.StableId;
        _selectedObject = info;

        if (centerOnObject)
            CenterMapOn(_minimapManager.WorldToNormalizedMapPoint(info.Position), _searchZoom);

        SetInfoText(BuildObjectInfo(info));
        SetRouteButtonVisible(true);
        SetClearButtonVisible(true);
        UpdateMarkers();
    }

    private void UpdateMarkers()
    {
        if (_markersGraphic == null || _minimapManager == null || _rawImage == null)
            return;

        var hasPlayer = _player != null;
        var playerPoint = hasPlayer
            ? _minimapManager.WorldToNormalizedMapPoint(_player.position)
            : Vector2.zero;
        var playerYaw = hasPlayer ? _player.eulerAngles.y : 0f;

        _markersGraphic.SetView(_rawImage.uvRect, _selectedObjectId, hasPlayer, playerPoint, playerYaw);

        if (_objectIconLayer != null)
            _objectIconLayer.SetView(_rawImage.uvRect, _selectedObjectId);
    }

    private void OnObjectIconClicked(MinimapObjectInfo info)
    {
        if (info == null)
            return;

        SelectObject(info, false);
    }

    private void UpdatePath()
    {
        var selectedObject = _minimapManager != null ? _minimapManager.RouteTargetObject : null;
        var routeTargetId = _minimapManager != null ? _minimapManager.RouteTargetObjectId : null;

        if (_pathGraphic == null || _player == null ||
            (selectedObject == null &&
             (!routeTargetId.HasValue ||
              !_minimapManager.TryGetObject(routeTargetId.Value, _minimapManager.RouteTargetFeatureType, out selectedObject))))
        {
            _pathGraphic?.ClearPath();
            return;
        }

        _pathGraphic.SetPath(
            _minimapManager.WorldToNormalizedMapPoint(_player.position),
            _minimapManager.WorldToNormalizedMapPoint(selectedObject.Position),
            _rawImage.uvRect
        );
    }

    private void OnRouteButtonClicked()
    {
        if (_selectedObject == null || _minimapManager == null)
            return;

        _minimapManager.TrySetRouteTarget(_selectedObject.StableId, GetPrimaryRouteFeature(_selectedObject));
    }

    private void OnClearButtonClicked()
    {
        _selectedObjectId = null;
        _selectedObject = null;
        _minimapManager?.ClearRouteTarget();
        SetInfoText("Select object on map");
        SetRouteButtonVisible(false);
        SetClearButtonVisible(false);
        UpdateMarkers();
        UpdatePath();
    }

    private void OnLanguageChanged()
    {
        if (_selectedObject != null)
        {
            SetInfoText(BuildObjectInfo(_selectedObject));
            return;
        }

        GameLocalization.Apply(_infoText);
    }

    private static System.Type GetPrimaryRouteFeature(MinimapObjectInfo info)
    {
        var content = info?.Content;

        if (content == null)
            return null;

        if (content.Has<FurnaceFeature>())
            return typeof(FurnaceFeature);

        if (content.Has<CageFeature>())
            return typeof(CageFeature);

        if (content.Has<FunnelFeature>())
            return typeof(FunnelFeature);

        if (content.Has<EnergyManipulatorFeature>())
            return typeof(EnergyManipulatorFeature);

        if (content.Has<BuildingFeature>())
            return typeof(BuildingFeature);

        return null;
    }

    private void ResolvePlayer()
    {
        if (_player != null)
            return;

        ResolvePlayerController();

        if (_playerController != null)
            _player = _playerController.transform;
    }

    private void ResolvePlayerController()
    {
        if (_playerController != null)
            return;

        _playerController = FindFirstObjectByType<FirstPersonPlayerController>();
    }

    private string BuildObjectInfo(MinimapObjectInfo info)
    {
        var builder = new StringBuilder();
        var localPosition = GetPositionRelativeToCentralChunk(info.Position);
        builder.AppendLine($"ID #{info.StableId}");
        builder.AppendLine($"{GameLocalization.Translate("Type")}: {GameLocalization.Translate(info.DisplayName)}");
        builder.AppendLine($"{GameLocalization.Translate("Content")}: {GameLocalization.Translate(info.ContentId)}");
        builder.AppendLine($"{GameLocalization.Translate("Position")}: {localPosition.x:0.#}, {localPosition.y:0.#}");
        builder.AppendLine($"{GameLocalization.Translate("Biome")}: {GameLocalization.TranslateEnum(info.BiomeType)}");
        builder.AppendLine($"{GameLocalization.Translate("Region ID")}: {info.RegionId}");

        if (info.GoalNames.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine(GameLocalization.Translate("Goals"));

            for (var i = 0; i < info.GoalNames.Count; i++)
                builder.AppendLine($"- {GameLocalization.Translate(info.GoalNames[i])}");
        }
        else
        {
            builder.AppendLine();
            builder.AppendLine(GameLocalization.Translate("No active goals here"));
        }

        return builder.ToString();
    }

    private Vector2 GetPositionRelativeToCentralChunk(Vector2 worldPosition)
    {
        var centralChunk = WorldParameters.CentralChunk;
        var chunkSize = WorldParameters.ChunkSize;
        var centralChunkOrigin = new Vector2(centralChunk.x * chunkSize, centralChunk.y * chunkSize);
        return worldPosition - centralChunkOrigin;
    }

    private void ResolveSceneReferences()
    {
        var root = _minimapRoot != null ? _minimapRoot : transform.parent;

        if (_pathGraphic == null && root != null)
            _pathGraphic = root.GetComponentInChildren<MinimapPathGraphic>(true);

        if (_markersGraphic == null && root != null)
            _markersGraphic = root.GetComponentInChildren<MinimapObjectMarkersGraphic>(true);

        if (_objectIconLayer == null && root != null)
            _objectIconLayer = root.GetComponentInChildren<MinimapObjectIconLayer>(true);

        if (_controlsRoot == null && root != null)
            _controlsRoot = FindChild(root, "Minimap Controls") as RectTransform;

        if (_biomeToggle == null && root != null)
            _biomeToggle = root.GetComponentInChildren<Toggle>(true);

        if (_infoText == null && root != null)
        {
            var infoTransform = FindChild(root, "Object Info Text");
            _infoText = infoTransform != null ? infoTransform.GetComponent<TMP_Text>() : null;
        }

        if (_routeButton == null && root != null)
        {
            var routeButtonTransform = FindChild(root, "Build Route Button");
            _routeButton = routeButtonTransform != null ? routeButtonTransform.GetComponent<Button>() : null;
        }

        if (_clearButton == null && root != null)
        {
            var clearButtonTransform = FindChild(root, "Clear Selection Button");
            _clearButton = clearButtonTransform != null ? clearButtonTransform.GetComponent<Button>() : null;
        }

        if ((_highlightImages == null || _highlightImages.Length < 2) && root != null)
            _highlightImages = new RawImage[2];

        if (root != null)
        {
            if (GetHighlightImage(0) == null)
            {
                var highlight = FindChild(root, "Region Highlight 1");
                _highlightImages[0] = highlight != null ? highlight.GetComponent<RawImage>() : null;
            }

            if (GetHighlightImage(1) == null)
            {
                var highlight = FindChild(root, "Region Highlight 2");
                _highlightImages[1] = highlight != null ? highlight.GetComponent<RawImage>() : null;
            }
        }
    }

    private Transform FindChild(Transform root, string childName)
    {
        if (root == null)
            return null;

        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);

            if (child.name == childName)
                return child;

            var nestedChild = FindChild(child, childName);

            if (nestedChild != null)
                return nestedChild;
        }

        return null;
    }

    private RawImage GetHighlightImage(int index)
    {
        return _highlightImages != null && index >= 0 && index < _highlightImages.Length
            ? _highlightImages[index]
            : null;
    }

    private void SyncHighlightUvRect()
    {
        for (var i = 0; i < 2; i++)
        {
            var highlight = GetHighlightImage(i);

            if (highlight != null)
                highlight.uvRect = _rawImage.uvRect;
        }
    }

    private void SyncPathUvRect()
    {
        if (_pathGraphic != null && _rawImage != null)
            _pathGraphic.SetUvRect(_rawImage.uvRect);
    }

    private void SetControlsVisible(bool visible)
    {
        if (_controlsRoot != null)
            _controlsRoot.gameObject.SetActive(visible);
    }

    private void SetInfoText(string text)
    {
        if (_infoText != null)
            _infoText.text = GameLocalization.Translate(text);
    }

    private void SetRouteButtonVisible(bool visible)
    {
        if (_routeButton != null)
            _routeButton.gameObject.SetActive(visible);
    }

    private void SetClearButtonVisible(bool visible)
    {
        if (_clearButton != null)
            _clearButton.gameObject.SetActive(visible);
    }

    private void BlockPlayerInputs()
    {
        if (_blockedPlayerInputs)
            return;

        ResolvePlayerController();
        _blockedPlayerInputs = true;

        if (_playerController != null)
        {
            _playerController.BlockMovement();
            _playerController.BlockCameraLook();
            _playerController.ReleaseCursor();
            return;
        }

        _previousCursorLockMode = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UnblockPlayerInputs()
    {
        if (!_blockedPlayerInputs)
            return;

        _blockedPlayerInputs = false;

        if (_playerController != null)
        {
            _playerController.UnblockMovement();
            _playerController.UnblockCameraLook();
            _playerController.LockCursorBySettings();
            return;
        }

        Cursor.lockState = _previousCursorLockMode;
        Cursor.visible = _previousCursorVisible;
    }

    private void ReleaseActivity()
    {
        if (!_hasActiveActivity)
            return;

        _hasActiveActivity = false;
        PlayerActivityManager.Current?.Deactivate(this);
    }

    private void FadeHighlight(RawImage image, float alpha)
    {
        if (image == null)
            return;

        image.DOKill();
        image.DOFade(alpha, _hoverFadeDuration).SetEase(Ease.OutQuad);
    }

    private static void SetAlpha(RawImage image, float alpha)
    {
        var color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private void KillTweens()
    {
        if (_minimapRoot != null)
            _minimapRoot.DOKill();

        for (var i = 0; i < 2; i++)
        {
            var highlight = GetHighlightImage(i);

            if (highlight != null)
                highlight.DOKill();
        }
    }
}
