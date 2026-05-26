using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class EnergyManipulatorMapView : MonoBehaviour
{
    private bool _ignoreNextMapClick;
    private readonly List<RaycastResult> _uiRaycastResults = new();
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

    private bool _wasLeftClickPressed;
    private bool _wasRightClickPressed;
    
    [SerializeField] private Color32 _hoverColor = new(255, 255, 255, 140);
    [SerializeField] private Color32 _sourceColor = new(255, 64, 64, 170);
    [SerializeField] private Color32 _targetColor = new(64, 190, 255, 170);

    [SerializeField, Min(1f)] private float _minZoom = 1f;
    [SerializeField, Min(1f)] private float _maxZoom = 10f;
    [SerializeField, Min(1.01f)] private float _zoomStep = 1.18f;

    private InputSystem_Actions _inputActions;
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
        Bind();
        BindInputs();
        RefreshAll();
        SelectSourceFromManipulatorPosition();
    }

    private void SelectSourceFromManipulatorPosition()
    {
        if (_sourceRegionId.HasValue)
            return;

        if (_minimapManager == null)
            return;

        var worldPosition = new Vector2(transform.position.x, transform.position.z);
        var mapPoint = _minimapManager.WorldToNormalizedMapPoint(worldPosition);

        if (_minimapManager.TryGetRegionId(mapPoint, out var regionId))
        {
            _sourceRegionId = regionId;
            _targetRegionId = null;
            RefreshAll();
            SetInfoText(FormatSourceAndSelectTarget(regionId));
        }
    }
    
    private void OnDisable()
    {
        Unbind();
        UnbindInputs();
    }

    private void Update()
    {
        if (_inputActions == null)
            return;

        var mousePosition = _inputActions.UI.Point.ReadValue<Vector2>();

        if (TryGetRegion(mousePosition, out var regionId))
            SetHoveredRegion(regionId);
        else
            SetHoveredRegion(-1);

        var leftPressed = _inputActions.UI.Click.IsPressed();
        var rightPressed = _inputActions.UI.RightClick.IsPressed();

        if (leftPressed && !_wasLeftClickPressed)
            HandleLeftClick(mousePosition);

        if (rightPressed && !_wasRightClickPressed)
            HandleRightClick(mousePosition);

        _wasLeftClickPressed = leftPressed;
        _wasRightClickPressed = rightPressed;
    }

    private static bool IsInsideLayer(Transform target, Component layer)
    {
        if (target == null || layer == null)
            return false;

        return target == layer.transform || target.IsChildOf(layer.transform);
    }
    
    private bool IsMapUi(Transform target)
    {
        return IsInsideLayer(target, _mapImage) ||
               IsInsideLayer(target, _hoverHighlight) ||
               IsInsideLayer(target, _sourceHighlight) ||
               IsInsideLayer(target, _targetHighlight) ||
               IsInsideLayer(target, _markersGraphic) ||
               IsInsideLayer(target, _objectIconLayer);
    }
    
    private bool IsPointerOverBlockingUi(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        _uiRaycastResults.Clear();

        var pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        EventSystem.current.RaycastAll(pointerData, _uiRaycastResults);

        for (var i = 0; i < _uiRaycastResults.Count; i++)
        {
            var target = _uiRaycastResults[i].gameObject;

            if (target == null)
                continue;

            if (IsMapUi(target.transform))
                continue;

            if (target.GetComponentInParent<TMP_InputField>() != null)
                return true;

            if (target.GetComponentInParent<Button>() != null)
                return true;

            if (target.GetComponentInParent<Toggle>() != null)
                return true;

            if (target.GetComponentInParent<Scrollbar>() != null)
                return true;

            if (target.GetComponentInParent<Slider>() != null)
                return true;

            if (target.GetComponentInParent<ScrollRect>() != null)
                return true;
        }

        return false;
    }
    
    private void Bind()
    {
        if (_minimapManager == null)
            _minimapManager = MinimapManager.Instance;

        if (_minimapManager != null)
        {
            _minimapManager.OnTextureReady.RemoveListener(SetTexture);
            _minimapManager.OnTextureReady.AddListener(SetTexture);

            if (_minimapManager.CurrentTexture != null)
                SetTexture(_minimapManager.CurrentTexture);
        }

        if (_markersGraphic != null)
            _markersGraphic.Bind(_minimapManager);

        if (_objectIconLayer != null)
            _objectIconLayer.Bind(_minimapManager, OnObjectIconClicked);

        if (_transferButton != null)
        {
            _transferButton.onClick.RemoveListener(Transfer);
            _transferButton.onClick.AddListener(Transfer);
        }

        BindInput(_vibeInput);
        BindInput(_electricInput);
        BindInput(_smileInput);
    }

    private void Unbind()
    {
        if (_minimapManager != null)
            _minimapManager.OnTextureReady.RemoveListener(SetTexture);

        if (_transferButton != null)
            _transferButton.onClick.RemoveListener(Transfer);

        UnbindInput(_vibeInput);
        UnbindInput(_electricInput);
        UnbindInput(_smileInput);
    }

    private void BindInputs()
    {
        _inputActions ??= new InputSystem_Actions();
        _inputActions.UI.Enable();

        _inputActions.UI.ScrollWheel.performed -= OnScrollWheel;
        _inputActions.UI.ScrollWheel.performed += OnScrollWheel;
    }

    private void UnbindInputs()
    {
        if (_inputActions == null)
            return;

        _inputActions.UI.ScrollWheel.performed -= OnScrollWheel;
    }

    private void OnDestroy()
    {
        _inputActions?.Disable();
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private bool IsPointerOverObjectIcon(Vector2 screenPosition)
    {
        if (EventSystem.current == null || _objectIconLayer == null)
            return false;

        _uiRaycastResults.Clear();

        var pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        EventSystem.current.RaycastAll(pointerData, _uiRaycastResults);

        for (var i = 0; i < _uiRaycastResults.Count; i++)
        {
            var target = _uiRaycastResults[i].gameObject;

            if (target == null)
                continue;

            if (target.transform == _objectIconLayer.transform ||
                target.transform.IsChildOf(_objectIconLayer.transform))
            {
                return true;
            }
        }

        return false;
    }
    
    private void HandleLeftClick(Vector2 mousePosition)
    {
        if (IsPointerOverObjectIcon(mousePosition))
            return;
        
        if (IsPointerOverBlockingUi(mousePosition))
            return;

        if (!TryGetRegion(mousePosition, out var regionId))
            return;

        if (_sourceRegionId == regionId)
            return;
        
        _selectedObjectId = null;
        _targetRegionId = regionId;

        RefreshAll();
        SetInfoText(FormatSourceAndTarget(_sourceRegionId, _targetRegionId));
    }

    private void HandleRightClick(Vector2 mousePosition)
    {
        if (IsPointerOverBlockingUi(mousePosition))
            return;

        if (!IsPointerOverMap(mousePosition))
            return;

        _targetRegionId = null;
        _selectedObjectId = null;

        RefreshAll();

        if (_sourceRegionId.HasValue)
            SetInfoText(FormatSourceAndSelectTarget(_sourceRegionId.Value));
        else
            SetInfoText("Select target region");
    }

    private void OnScrollWheel(InputAction.CallbackContext context)
    {
        var scroll = context.ReadValue<Vector2>().y;

        if (Mathf.Abs(scroll) <= Mathf.Epsilon)
            return;

        var mousePosition = _inputActions.UI.Point.ReadValue<Vector2>();

        if (IsPointerOverBlockingUi(mousePosition))
            return;

        if (!IsPointerOverMap(mousePosition))
            return;

        ZoomAt(mousePosition, scroll / 120f);
    }

    private bool TryGetRegion(Vector2 screenPosition, out int regionId)
    {
        regionId = 0;

        if (_minimapManager == null || _mapImage == null || _mapRect == null)
            return false;

        if (!TryGetNormalizedMapPoint(screenPosition, out var mapPoint))
            return false;

        return _minimapManager.TryGetRegionId(mapPoint, out regionId);
    }

    private bool TryGetNormalizedMapPoint(Vector2 screenPosition, out Vector2 mapPoint)
    {
        mapPoint = default;

        if (_mapImage == null || _mapRect == null)
            return false;

        var eventCamera = GetUiCamera();

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, screenPosition, eventCamera, out var localPoint))
            return false;

        if (!TryGetLocalNormalizedPoint(localPoint, out var localNormalized))
            return false;

        var uvRect = _mapImage.uvRect;

        mapPoint = new Vector2(
            uvRect.x + localNormalized.x * uvRect.width,
            uvRect.y + localNormalized.y * uvRect.height
        );

        return mapPoint.x >= 0f &&
               mapPoint.x <= 1f &&
               mapPoint.y >= 0f &&
               mapPoint.y <= 1f;
    }

    private bool IsPointerOverMap(Vector2 screenPosition)
    {
        if (_mapRect == null)
            return false;

        var eventCamera = GetUiCamera();

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, screenPosition, eventCamera, out var localPoint))
            return false;

        return TryGetLocalNormalizedPoint(localPoint, out _);
    }

    private Camera GetUiCamera()
    {
        var canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
            return null;

        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        if (canvas.worldCamera != null)
            return canvas.worldCamera;

        return Camera.main;
    }

    private bool TryGetLocalNormalizedPoint(Vector2 localPoint, out Vector2 localNormalized)
    {
        localNormalized = default;

        if (_mapRect == null)
            return false;

        var rect = _mapRect.rect;

        if (!rect.Contains(localPoint))
            return false;

        localNormalized = new Vector2(
            Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x),
            Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y)
        );

        return true;
    }

    private void ZoomAt(Vector2 screenPosition, float scroll)
    {
        if (_mapImage == null || _mapRect == null)
            return;

        var eventCamera = GetUiCamera();

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, screenPosition, eventCamera, out var localPoint))
            return;

        if (!TryGetLocalNormalizedPoint(localPoint, out var localNormalized))
            return;

        var currentUvRect = _mapImage.uvRect;

        var mapPointBeforeZoom = new Vector2(
            currentUvRect.x + localNormalized.x * currentUvRect.width,
            currentUvRect.y + localNormalized.y * currentUvRect.height
        );

        var currentZoom = 1f / Mathf.Max(currentUvRect.width, 0.0001f);
        var zoomMultiplier = Mathf.Pow(_zoomStep, scroll);
        var targetZoom = Mathf.Clamp(currentZoom * zoomMultiplier, _minZoom, Mathf.Max(_minZoom, _maxZoom));
        var targetSize = 1f / targetZoom;

        SetMapUvRect(new Rect(
            Mathf.Clamp(mapPointBeforeZoom.x - localNormalized.x * targetSize, 0f, 1f - targetSize),
            Mathf.Clamp(mapPointBeforeZoom.y - localNormalized.y * targetSize, 0f, 1f - targetSize),
            targetSize,
            targetSize
        ));
    }

    private void Transfer()
    {
        if (!_sourceRegionId.HasValue || !_targetRegionId.HasValue)
            return;

        var registry = EnergyRegistry.Instance;

        if (registry == null)
        {
            SetInfoText("Energy registry missing");
            return;
        }

        var deliveredEnergy = ReadRequestedEnergy();

        if (deliveredEnergy.IsEmpty)
        {
            SetInfoText("Enter energy amount");
            return;
        }

        if (!CanTransfer(deliveredEnergy))
        {
            SetInfoText("Not enough energy or route unavailable");
            RefreshAll();
            return;
        }

        if (!registry.TryTransferEnergy(_sourceRegionId.Value, _targetRegionId.Value, deliveredEnergy))
        {
            SetInfoText("Transfer failed");
            RefreshAll();
            return;
        }

        ClearInputs();
        RefreshAll();
        SetInfoText(FormatTransferredEnergy(_sourceRegionId.Value, _targetRegionId.Value));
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
        int? hoverRegion = null;

        if (_hoveredRegionId >= 0 &&
            _hoveredRegionId != _sourceRegionId &&
            _hoveredRegionId != _targetRegionId)
        {
            hoverRegion = _hoveredRegionId;
        }

        SetRegionHighlight(_hoverHighlight, hoverRegion, _hoverColor);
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
        if (_transferButton == null)
            return;

        _transferButton.interactable =
            _sourceRegionId.HasValue &&
            _targetRegionId.HasValue &&
            CanTransfer(ReadRequestedEnergy());
    }

    private void SetAvailableText(TMP_Text text, EnergyType energyType)
    {
        if (text == null)
            return;

        if (!_sourceRegionId.HasValue)
        {
            text.text = FormatEnergyLine(energyType, "select source");
            return;
        }

        var registry = EnergyRegistry.Instance;

        if (registry == null)
        {
            text.text = FormatEnergyLine(energyType, "registry missing");
            return;
        }

        var sourceEnergy = registry.GetEnergy(_sourceRegionId.Value).GetCents(energyType);

        if (!_targetRegionId.HasValue)
        {
            text.text = FormatEnergyAtSource(energyType, sourceEnergy);
            return;
        }

        var cost = registry.GetTransferCostCents(_sourceRegionId.Value, _targetRegionId.Value, energyType);

        if (cost == int.MaxValue)
        {
            text.text = FormatEnergyLine(energyType, "route unavailable");
            return;
        }

        var transferable = registry.GetTransferableAmountCents(_sourceRegionId.Value, _targetRegionId.Value, energyType);
        text.text = FormatEnergyAvailable(energyType, transferable, cost);
    }

    private bool CanTransfer(EnergyVector requestedEnergy)
    {
        if (!_sourceRegionId.HasValue || !_targetRegionId.HasValue || requestedEnergy.IsEmpty)
            return false;

        var registry = EnergyRegistry.Instance;

        if (registry == null)
            return false;

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var amount = requestedEnergy.GetCents(energyType);

            if (amount <= 0)
                continue;

            if (amount > registry.GetTransferableAmountCents(_sourceRegionId.Value, _targetRegionId.Value, energyType))
                return false;
        }

        return true;
    }

    private void OnInputChanged(string value)
    {
        RefreshTransferButton();
    }

    private void SetMapUvRect(Rect uvRect)
    {
        if (_mapImage == null)
            return;

        _mapImage.uvRect = uvRect;
        SyncHighlightUvRects();
        RefreshMarkers();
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

        // ВАЖНО: текстуру просим белую, а цвет задаём через RawImage.color.
        // Иначе если MinimapManager кеширует texture только по regionId,
        // target может получить белую hover-текстуру.
        image.texture = _minimapManager.GetRegionHighlightTexture(
            regionId.Value,
            new Color32(255, 255, 255, 255)
        );

        image.color = color;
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

        // Отменяем выбранный target-регион
        _targetRegionId = null;

        _selectedObjectId = info.StableId;
        SetInfoText(BuildObjectInfo(info));
        RefreshAll();
    }

    private string BuildObjectInfo(MinimapObjectInfo info)
    {
        var builder = new StringBuilder();

        builder.AppendLine($"ID #{info.StableId}");
        builder.AppendLine($"{GameLocalization.Translate("Type")}: {info.DisplayName}");
        builder.AppendLine($"{GameLocalization.Translate("Content")}: {info.ContentId}");
        builder.AppendLine($"{GameLocalization.Translate("Biome")}: {GameLocalization.TranslateEnum(info.BiomeType)}");
        builder.AppendLine($"{GameLocalization.Translate("Region ID")}: {info.RegionId}");

        if (info.GoalNames.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine(GameLocalization.Translate("Goals"));

            for (var i = 0; i < info.GoalNames.Count; i++)
                builder.AppendLine($"- {info.GoalNames[i]}");
        }
        else
        {
            builder.AppendLine();
            builder.AppendLine(GameLocalization.Translate("No active goals here"));
        }

        return builder.ToString();
    }

    private void SetInfoText(string text)
    {
        if (_infoText != null)
            _infoText.text = GameLocalization.Translate(text);
    }

    private void ClearSelection()
    {
        _sourceRegionId = null;
        _targetRegionId = null;
        _selectedObjectId = null;
        SetHoveredRegion(-1);
        RefreshAll();
        SetInfoText("Select source region");
    }

    private static string FormatSourceAndSelectTarget(int regionId)
    {
        return GameLocalization.IsRussian
            ? $"Источник: {regionId}\nВыберите цель"
            : $"Source region: {regionId}\nSelect target region";
    }

    private static string FormatSourceAndTarget(int? sourceRegionId, int? targetRegionId)
    {
        return GameLocalization.IsRussian
            ? $"Источник: {sourceRegionId}\nЦель: {targetRegionId}"
            : $"Source region: {sourceRegionId}\nTarget region: {targetRegionId}";
    }

    private static string FormatTransferredEnergy(int sourceRegionId, int targetRegionId)
    {
        return GameLocalization.IsRussian
            ? $"Передано\nИз {sourceRegionId}\nВ {targetRegionId}"
            : $"Transferred energy\nFrom region {sourceRegionId}\nTo region {targetRegionId}";
    }

    private static string FormatEnergyLine(EnergyType energyType, string status)
    {
        return $"{FormatEnergyTypeShort(energyType)}: {GameLocalization.Translate(status)}";
    }

    private static string FormatEnergyAtSource(EnergyType energyType, int sourceEnergy)
    {
        return GameLocalization.IsRussian
            ? $"{FormatEnergyTypeShort(energyType)}: {EnergyVector.FormatCents(sourceEnergy)} ист."
            : $"{energyType}: {EnergyVector.FormatCents(sourceEnergy)} at source";
    }

    private static string FormatEnergyAvailable(EnergyType energyType, int transferable, int cost)
    {
        var amount = EnergyVector.FormatCents(transferable);
        var costMultiplier = EnergyVector.FormatCents(100 + Mathf.Max(0, cost));

        return GameLocalization.IsRussian
            ? $"{FormatEnergyTypeShort(energyType)}: {amount} дост. x{costMultiplier}"
            : $"{energyType}: {amount} available, cost x{costMultiplier}";
    }

    private static string FormatEnergyTypeShort(EnergyType energyType)
    {
        if (!GameLocalization.IsRussian)
            return energyType.ToString();

        return energyType switch
        {
            EnergyType.Vibe => "V",
            EnergyType.Electric => "E",
            EnergyType.Smile => "S",
            _ => GameLocalization.TranslateEnum(energyType)
        };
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

    private EnergyVector ReadRequestedEnergy()
    {
        return EnergyVector.FromCents(
            ReadAmountCents(_vibeInput),
            ReadAmountCents(_electricInput),
            ReadAmountCents(_smileInput)
        );
    }

    private static int ReadAmountCents(TMP_InputField input)
    {
        if (input == null || string.IsNullOrWhiteSpace(input.text))
            return 0;

        return EnergyVector.TryParseCents(input.text, out var cents) ? cents : 0;
    }

    private void BindInput(TMP_InputField input)
    {
        if (input == null)
            return;

        input.onValueChanged.RemoveListener(OnInputChanged);
        input.onValueChanged.AddListener(OnInputChanged);
        input.onEndEdit.RemoveListener(NormalizeInput);
        input.onEndEdit.AddListener(NormalizeInput);
    }

    private void UnbindInput(TMP_InputField input)
    {
        if (input != null)
        {
            input.onValueChanged.RemoveListener(OnInputChanged);
            input.onEndEdit.RemoveListener(NormalizeInput);
        }
    }

    private void NormalizeInput(string value)
    {
        NormalizeInput(_vibeInput);
        NormalizeInput(_electricInput);
        NormalizeInput(_smileInput);
        RefreshTransferButton();
    }

    private static void NormalizeInput(TMP_InputField input)
    {
        if (input == null || string.IsNullOrWhiteSpace(input.text))
            return;

        if (EnergyVector.TryParseCents(input.text, out var cents))
            input.SetTextWithoutNotify(EnergyVector.FormatCents(cents));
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
            input = inputRoot != null
                ? inputRoot.GetComponentInChildren<TMP_InputField>(true)
                : row.GetComponentInChildren<TMP_InputField>(true);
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
