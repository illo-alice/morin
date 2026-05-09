using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InventoryTooltip : MonoBehaviour
{
    private static InventoryTooltip _instance;

    [SerializeField] private Vector2 _cursorOffset = new(18f, -18f);
    [SerializeField] private RectTransform _panel;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _countText;
    [SerializeField] private bool _ignoreRaycasts = true;
    [SerializeField] private float _cursorGap = 28f;

    private Canvas _canvas;
    private RectTransform _canvasRect;
    private Camera _eventCamera;

    private void Awake()
    {
        _instance = this;

        if (_panel == null)
            _panel = transform as RectTransform;

        _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        _canvasRect = _canvas != null ? _canvas.transform as RectTransform : null;
        _eventCamera = _canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas?.worldCamera;

        if (_ignoreRaycasts)
            DisableRaycastTargets();

        if (_panel != null)
            _panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    public static InventoryTooltip Instance => _instance;

    private void OnEnable()
    {
        InventoryItem.DragStateChanged += OnInventoryDragStateChanged;

        if (InventoryItem.IsAnyItemDragging)
            Hide();
    }

    private void OnDisable()
    {
        InventoryItem.DragStateChanged -= OnInventoryDragStateChanged;
    }

    public void Show(CMSContent itemContent, int count, Vector2 screenPosition)
    {
        if (InventoryItem.IsAnyItemDragging)
        {
            Hide();
            return;
        }

        if (itemContent == null)
        {
            Hide();
            return;
        }

        itemContent.TryGet<IContentDisplayFeature>(out var display);

        if (_nameText != null)
            _nameText.text = display == null || string.IsNullOrWhiteSpace(display.DisplayName) ? "Item" : display.DisplayName;

        if (_descriptionText != null)
        {
            var description = display?.Description ?? string.Empty;
            _descriptionText.text = description;
            _descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
        }

        if (_countText != null)
        {
            _countText.text = $"x{count}";
            _countText.gameObject.SetActive(count > 1);
        }

        if (_panel != null)
            _panel.gameObject.SetActive(true);

        SetPosition(screenPosition);
    }

    public void SetPosition(Vector2 screenPosition)
    {
        if (_panel == null || !_panel.gameObject.activeSelf || _canvasRect == null)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            screenPosition,
            _eventCamera,
            out var cursorLocalPosition);

        Canvas.ForceUpdateCanvases();

        var canvasBounds = _canvasRect.rect;
        var tooltipRect = _panel.rect;
        var offsetX = Mathf.Max(Mathf.Abs(_cursorOffset.x), _cursorGap);
        var offsetY = Mathf.Max(Mathf.Abs(_cursorOffset.y), _cursorGap);
        var hasSpaceRight = cursorLocalPosition.x + offsetX + tooltipRect.width <= canvasBounds.xMax;
        var hasSpaceAbove = cursorLocalPosition.y + offsetY + tooltipRect.height <= canvasBounds.yMax;
        var hasSpaceBelow = cursorLocalPosition.y - offsetY - tooltipRect.height >= canvasBounds.yMin;
        var showAbove = hasSpaceAbove || !hasSpaceBelow;
        var offset = new Vector2(
            hasSpaceRight ? offsetX : -offsetX,
            showAbove ? offsetY : -offsetY);

        _panel.pivot = new Vector2(hasSpaceRight ? 0f : 1f, showAbove ? 0f : 1f);
        _panel.anchoredPosition = cursorLocalPosition + offset;
        ClampToCanvas(cursorLocalPosition);
    }

    public void Hide()
    {
        if (_panel != null)
            _panel.gameObject.SetActive(false);
    }

    private void OnInventoryDragStateChanged(bool isDragging)
    {
        if (isDragging)
            Hide();
    }

    private void ClampToCanvas(Vector2 cursorLocalPosition)
    {
        Canvas.ForceUpdateCanvases();

        var canvasBounds = _canvasRect.rect;
        var tooltipRect = _panel.rect;
        var position = _panel.anchoredPosition;
        var pivot = _panel.pivot;
        var minX = position.x - tooltipRect.width * pivot.x;
        var maxX = position.x + tooltipRect.width * (1f - pivot.x);
        var minY = position.y - tooltipRect.height * pivot.y;
        var maxY = position.y + tooltipRect.height * (1f - pivot.y);

        if (maxX > canvasBounds.xMax)
            position.x -= maxX - canvasBounds.xMax;

        if (minX < canvasBounds.xMin)
            position.x += canvasBounds.xMin - minX;

        if (minY < canvasBounds.yMin)
            position.y += canvasBounds.yMin - minY;

        if (maxY > canvasBounds.yMax)
            position.y -= maxY - canvasBounds.yMax;

        _panel.anchoredPosition = position;
        PushAwayFromCursor(cursorLocalPosition);
    }

    private void PushAwayFromCursor(Vector2 cursorLocalPosition)
    {
        var tooltipRect = _panel.rect;
        var position = _panel.anchoredPosition;
        var pivot = _panel.pivot;
        var minX = position.x - tooltipRect.width * pivot.x;
        var maxX = position.x + tooltipRect.width * (1f - pivot.x);
        var minY = position.y - tooltipRect.height * pivot.y;
        var maxY = position.y + tooltipRect.height * (1f - pivot.y);

        var cursorMinX = cursorLocalPosition.x - _cursorGap;
        var cursorMaxX = cursorLocalPosition.x + _cursorGap;
        var cursorMinY = cursorLocalPosition.y - _cursorGap;
        var cursorMaxY = cursorLocalPosition.y + _cursorGap;
        var overlapsCursor =
            minX < cursorMaxX &&
            maxX > cursorMinX &&
            minY < cursorMaxY &&
            maxY > cursorMinY;

        if (!overlapsCursor)
            return;

        var canvasBounds = _canvasRect.rect;
        var abovePositionY = cursorLocalPosition.y + _cursorGap + tooltipRect.height * pivot.y;
        var belowPositionY = cursorLocalPosition.y - _cursorGap - tooltipRect.height * (1f - pivot.y);
        var canMoveAbove = abovePositionY + tooltipRect.height * (1f - pivot.y) <= canvasBounds.yMax;

        position.y = canMoveAbove ? abovePositionY : Mathf.Max(belowPositionY, canvasBounds.yMin + tooltipRect.height * pivot.y);
        _panel.anchoredPosition = position;
    }

    private void DisableRaycastTargets()
    {
        if (_panel == null)
            return;

        foreach (var graphic in _panel.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
    }
}
