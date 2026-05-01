using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EnergyManipulatorMapView : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private MinimapManager _minimapManager;
    [SerializeField] private RawImage _mapImage;
    [SerializeField] private RawImage _hoverHighlight;
    [SerializeField] private RawImage _sourceHighlight;
    [SerializeField] private RawImage _targetHighlight;
    [SerializeField] private MinimapObjectMarkersGraphic _markersGraphic;
    [SerializeField] private MinimapObjectIconLayer _objectIconLayer;
    [SerializeField] private TMP_Text _infoText;
    [SerializeField] private TMP_InputField _vibeInput;
    [SerializeField] private TMP_InputField _electricInput;
    [SerializeField] private TMP_InputField _smileInput;
    [SerializeField] private TMP_Text _vibeAvailableText;
    [SerializeField] private TMP_Text _electricAvailableText;
    [SerializeField] private TMP_Text _smileAvailableText;
    [SerializeField] private Button _transferButton;
    [SerializeField] private Color32 _hoverColor = new(255, 255, 255, 140);
    [SerializeField] private Color32 _sourceColor = new(255, 64, 64, 170);
    [SerializeField] private Color32 _targetColor = new(64, 190, 255, 170);

    private RectTransform _mapRect;
    private int _hoveredRegionId = -1;
    private int? _sourceRegionId;
    private int? _targetRegionId;
    private int? _selectedObjectId;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (_minimapManager != null)
        {
            _minimapManager.OnTextureReady.AddListener(SetTexture);

            if (_minimapManager.CurrentTexture != null)
                SetTexture(_minimapManager.CurrentTexture);

            if (_markersGraphic != null)
                _markersGraphic.Bind(_minimapManager);

            if (_objectIconLayer != null)
                _objectIconLayer.Bind(_minimapManager, OnObjectIconClicked);
        }

        if (_transferButton != null)
            _transferButton.onClick.AddListener(Transfer);

        BindInput(_vibeInput);
        BindInput(_electricInput);
        BindInput(_smileInput);
        RefreshAll();
    }

    private void OnDisable()
    {
        if (_minimapManager != null)
            _minimapManager.OnTextureReady.RemoveListener(SetTexture);

        if (_transferButton != null)
            _transferButton.onClick.RemoveListener(Transfer);

        UnbindInput(_vibeInput);
        UnbindInput(_electricInput);
        UnbindInput(_smileInput);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (TryGetRegion(eventData, out var regionId))
            SetHoveredRegion(regionId);
        else
            SetHoveredRegion(-1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHoveredRegion(-1);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!TryGetRegion(eventData, out var regionId))
            return;

        if (!_sourceRegionId.HasValue || _targetRegionId.HasValue)
        {
            _sourceRegionId = regionId;
            _targetRegionId = null;
        }
        else
        {
            _targetRegionId = regionId;
        }

        RefreshAll();
    }

    private void Transfer()
    {
        if (!_sourceRegionId.HasValue || !_targetRegionId.HasValue)
            return;

        var registry = EnergyRegistry.Instance;

        if (registry == null)
            return;

        var deliveredEnergy = new EnergyVector(
            ReadAmount(_vibeInput),
            ReadAmount(_electricInput),
            ReadAmount(_smileInput)
        );

        if (!registry.TryTransferEnergy(_sourceRegionId.Value, _targetRegionId.Value, deliveredEnergy))
        {
            SetInfoText("Transfer failed");
            return;
        }

        ClearInputs();
        RefreshAll();
        SetInfoText($"Transferred energy\nFrom region {_sourceRegionId.Value}\nTo region {_targetRegionId.Value}");
    }

    private void RefreshAll()
    {
        RefreshHighlights();
        RefreshMarkers();
        RefreshAvailableTexts();
        RefreshTransferButton();
    }

    private void RefreshHighlights()
    {
        SetRegionHighlight(_hoverHighlight, _hoveredRegionId >= 0 ? _hoveredRegionId : null, _hoverColor);
        SetRegionHighlight(_sourceHighlight, _sourceRegionId, _sourceColor);
        SetRegionHighlight(_targetHighlight, _targetRegionId, _targetColor);
        SyncHighlightUvRects();
    }

    private void RefreshMarkers()
    {
        if (_markersGraphic != null && _minimapManager != null && _mapImage != null)
            _markersGraphic.SetView(_mapImage.uvRect, _selectedObjectId, false, Vector2.zero, 0f);

        if (_objectIconLayer != null && _mapImage != null)
            _objectIconLayer.SetView(_mapImage.uvRect, _selectedObjectId);
    }

    private void RefreshAvailableTexts()
    {
        SetAvailableText(_vibeAvailableText, EnergyType.Vibe);
        SetAvailableText(_electricAvailableText, EnergyType.Electric);
        SetAvailableText(_smileAvailableText, EnergyType.Smile);
    }

    private void RefreshTransferButton()
    {
        if (_transferButton != null)
            _transferButton.interactable = _sourceRegionId.HasValue && _targetRegionId.HasValue && HasRequestedEnergy();
    }

    private void SetAvailableText(TMP_Text text, EnergyType energyType)
    {
        if (text == null)
            return;

        if (!_sourceRegionId.HasValue)
        {
            text.text = $"{energyType}: source not selected";
            return;
        }

        var registry = EnergyRegistry.Instance;

        if (registry == null)
        {
            text.text = $"{energyType}: registry missing";
            return;
        }

        var sourceEnergy = registry.GetEnergy(_sourceRegionId.Value).Get(energyType);

        if (!_targetRegionId.HasValue)
        {
            text.text = $"{energyType}: {sourceEnergy:0.##} at source";
            return;
        }

        var transferable = registry.GetTransferableAmount(_sourceRegionId.Value, _targetRegionId.Value, energyType);
        var cost = registry.GetTransferCost(_sourceRegionId.Value, _targetRegionId.Value, energyType);
        text.text = float.IsPositiveInfinity(cost)
            ? $"{energyType}: unavailable"
            : $"{energyType}: {transferable:0.##} available, cost x{1f + cost:0.##}";
    }

    private bool HasRequestedEnergy()
    {
        return ReadAmount(_vibeInput) > 0f ||
               ReadAmount(_electricInput) > 0f ||
               ReadAmount(_smileInput) > 0f;
    }

    private void OnInputChanged(string value)
    {
        RefreshTransferButton();
    }

    private bool TryGetRegion(PointerEventData eventData, out int regionId)
    {
        var eventCamera = GetEventCamera(eventData);
        var screenPosition = eventData != null ? eventData.position : default;
        return TryGetRegion(screenPosition, eventCamera, out regionId);
    }

    private bool TryGetRegion(Vector2 screenPosition, Camera eventCamera, out int regionId)
    {
        regionId = 0;

        if (_minimapManager == null || _mapImage == null || _mapRect == null)
            return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, screenPosition, eventCamera, out var localPoint))
            return false;

        var rect = _mapRect.rect;

        if (!rect.Contains(localPoint))
            return false;

        var localNormalized = new Vector2(
            Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x),
            Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y)
        );

        var uvRect = _mapImage.uvRect;
        var mapPoint = new Vector2(
            uvRect.x + localNormalized.x * uvRect.width,
            uvRect.y + localNormalized.y * uvRect.height
        );

        return _minimapManager.TryGetRegionId(mapPoint, out regionId);
    }

    private static Camera GetEventCamera(PointerEventData eventData)
    {
        if (eventData == null)
            return null;

        if (eventData.pressEventCamera != null)
            return eventData.pressEventCamera;

        if (eventData.enterEventCamera != null)
            return eventData.enterEventCamera;

        return eventData.pointerCurrentRaycast.module != null
            ? eventData.pointerCurrentRaycast.module.eventCamera
            : null;
    }

    private void SetHoveredRegion(int regionId)
    {
        if (_hoveredRegionId == regionId)
            return;

        _hoveredRegionId = regionId;
        RefreshHighlights();
    }

    private void SetTexture(Texture2D texture)
    {
        if (_mapImage != null)
            _mapImage.texture = texture;

        RefreshAll();
    }

    private void SetRegionHighlight(RawImage image, int? regionId, Color32 color)
    {
        if (image == null)
            return;

        if (!regionId.HasValue || _minimapManager == null)
        {
            image.enabled = false;
            image.texture = null;
            return;
        }

        image.enabled = true;
        image.texture = _minimapManager.GetRegionHighlightTexture(regionId.Value, color);
    }

    private void SyncHighlightUvRects()
    {
        if (_mapImage == null)
            return;

        SyncHighlightUvRect(_hoverHighlight);
        SyncHighlightUvRect(_sourceHighlight);
        SyncHighlightUvRect(_targetHighlight);
    }

    private void SyncHighlightUvRect(RawImage image)
    {
        if (image != null)
            image.uvRect = _mapImage.uvRect;
    }

    private void OnObjectIconClicked(MinimapObjectInfo info)
    {
        if (info == null)
            return;

        _selectedObjectId = info.StableId;
        SetInfoText(BuildObjectInfo(info));
        RefreshMarkers();
    }

    private string BuildObjectInfo(MinimapObjectInfo info)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"ID #{info.StableId}");
        builder.AppendLine($"Type: {(info.Kind == MinimapObjectKind.Building ? "Building" : info.PropType.ToString())}");
        builder.AppendLine($"Biome: {info.BiomeType}");
        builder.AppendLine($"Region ID: {info.RegionId}");

        if (info.GoalNames.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Goals");

            for (var i = 0; i < info.GoalNames.Count; i++)
                builder.AppendLine($"- {info.GoalNames[i]}");
        }
        else
        {
            builder.AppendLine();
            builder.AppendLine("No active goals here");
        }

        return builder.ToString();
    }

    private void SetInfoText(string text)
    {
        if (_infoText != null)
            _infoText.text = text;
    }

    private void ClearInputs()
    {
        SetInputText(_vibeInput, string.Empty);
        SetInputText(_electricInput, string.Empty);
        SetInputText(_smileInput, string.Empty);
    }

    private void SetInputText(TMP_InputField input, string value)
    {
        if (input != null)
            input.SetTextWithoutNotify(value);
    }

    private static float ReadAmount(TMP_InputField input)
    {
        if (input == null || string.IsNullOrWhiteSpace(input.text))
            return 0f;

        if (float.TryParse(input.text, NumberStyles.Float, CultureInfo.CurrentCulture, out var currentCultureValue))
            return Mathf.Max(0f, currentCultureValue);

        if (float.TryParse(input.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var invariantValue))
            return Mathf.Max(0f, invariantValue);

        return 0f;
    }

    private void BindInput(TMP_InputField input)
    {
        if (input != null)
            input.onValueChanged.AddListener(OnInputChanged);
    }

    private void UnbindInput(TMP_InputField input)
    {
        if (input != null)
            input.onValueChanged.RemoveListener(OnInputChanged);
    }

    private void ResolveReferences()
    {
        if (_minimapManager == null)
            _minimapManager = MinimapManager.Instance;

        if (_mapImage == null)
            _mapImage = FindChildComponent<RawImage>("Map Image");

        if (_hoverHighlight == null)
            _hoverHighlight = FindChildComponent<RawImage>("Hover Highlight");

        if (_sourceHighlight == null)
            _sourceHighlight = FindChildComponent<RawImage>("Source Highlight");

        if (_targetHighlight == null)
            _targetHighlight = FindChildComponent<RawImage>("Target Highlight");

        if (_infoText == null)
            _infoText = FindChildComponentInChildren<TMP_Text>("Info Text");

        ResolveEnergyRowReferences("Vibe Row", ref _vibeInput, ref _vibeAvailableText);
        ResolveEnergyRowReferences("Electric Row", ref _electricInput, ref _electricAvailableText);
        ResolveEnergyRowReferences("Smile Row", ref _smileInput, ref _smileAvailableText);

        if (_mapImage != null)
            _mapRect = _mapImage.rectTransform;

        var root = _mapImage != null ? _mapImage.transform.parent : transform;

        if (_markersGraphic == null && root != null)
            _markersGraphic = root.GetComponentInChildren<MinimapObjectMarkersGraphic>(true);

        if (_objectIconLayer == null && root != null)
            _objectIconLayer = root.GetComponentInChildren<MinimapObjectIconLayer>(true);
    }

    private void ResolveEnergyRowReferences(string rowName, ref TMP_InputField input, ref TMP_Text availableText)
    {
        var row = FindChild(transform, rowName);

        if (row == null)
            return;

        if (input == null)
        {
            var inputRoot = FindChild(row, "Input");
            input = inputRoot != null ? inputRoot.GetComponentInChildren<TMP_InputField>(true) : row.GetComponentInChildren<TMP_InputField>(true);
        }

        if (availableText == null)
        {
            var availableRoot = FindChild(row, "Available");

            if (availableRoot == null)
                availableRoot = FindChild(row, "Avaliable");

            availableText = availableRoot != null
                ? availableRoot.GetComponentInChildren<TMP_Text>(true)
                : row.GetComponentInChildren<TMP_Text>(true);
        }
    }

    private T FindChildComponent<T>(string childName) where T : Component
    {
        var child = FindChild(transform, childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private T FindChildComponentInChildren<T>(string childName) where T : Component
    {
        var child = FindChild(transform, childName);
        return child != null ? child.GetComponentInChildren<T>(true) : null;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        if (root == null)
            return null;

        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);

            if (child.name == childName)
                return child;

            var nested = FindChild(child, childName);

            if (nested != null)
                return nested;
        }

        return null;
    }
}
