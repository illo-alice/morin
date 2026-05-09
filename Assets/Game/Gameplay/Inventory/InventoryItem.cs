using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class InventoryItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static event Action<bool> DragStateChanged;

    [SerializeField] private Image image;
    [SerializeField] private TextMeshProUGUI countText;

    private static InventoryItem _activeDraggedItem;

    private CanvasGroup _canvasGroup;
    private RectTransform _rectTransform;
    private Transform _parentBeforeDrag;
    private Transform _parentAfterDrag;
    private Canvas _rootCanvas;
    private RectTransform _dragRoot;

    public InventorySlot OwnerSlot { get; private set; }
    public static bool IsAnyItemDragging => _activeDraggedItem != null;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        _rectTransform = GetComponent<RectTransform>();
        _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
    }

    public void Setup(InventorySlot ownerSlot)
    {
        OwnerSlot = ownerSlot;
        Refresh();
    }

    public void SetOwnerSlot(InventorySlot ownerSlot)
    {
        OwnerSlot = ownerSlot;
    }

    public void SetParentAfterDrag(Transform parent)
    {
        _parentAfterDrag = parent;
    }

    public void Refresh()
    {
        if (OwnerSlot == null || OwnerSlot.SlotData == null || OwnerSlot.SlotData.IsEmpty)
            return;

        var state = OwnerSlot.SlotData.State;

        if (image != null)
        {
            var icon = GetInventoryIcon(state.ItemContent);
            image.sprite = icon;
            image.enabled = icon != null;
        }

        if (countText != null)
        {
            countText.text = state.Count.ToString();
            countText.gameObject.SetActive(state.Count > 1);
        }
    }

    public void Configure(Image itemImage, TextMeshProUGUI itemCountText)
    {
        image = itemImage;
        countText = itemCountText;
    }

    private static Sprite GetInventoryIcon(CMSContent content)
    {
        if (content == null)
            return null;

        if (content.TryGet<IInventoryIconFeature>(out var inventoryIcon))
            return inventoryIcon.InventoryIcon;

        return null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (OwnerSlot == null || OwnerSlot.SlotData == null || OwnerSlot.SlotData.IsEmpty)
            return;

        SetActiveDrag(this);

        _parentBeforeDrag = transform.parent;
        _parentAfterDrag = _parentBeforeDrag;

        if (_canvasGroup != null)
            _canvasGroup.blocksRaycasts = false;

        if (_rootCanvas != null)
        {
            _dragRoot = _rootCanvas.transform as RectTransform;
            transform.SetParent(_rootCanvas.transform, true);
        }

        UpdateDragPosition(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (OwnerSlot == null || OwnerSlot.SlotData == null || OwnerSlot.SlotData.IsEmpty)
            return;

        UpdateDragPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_canvasGroup != null)
            _canvasGroup.blocksRaycasts = true;

        if (_parentAfterDrag == null)
            _parentAfterDrag = _parentBeforeDrag;

        transform.SetParent(_parentAfterDrag, false);
        transform.localPosition = Vector3.zero;
        ClearActiveDrag(this);
    }

    private void OnDisable()
    {
        ClearActiveDrag(this);
    }

    private void OnDestroy()
    {
        ClearActiveDrag(this);
    }

    private void UpdateDragPosition(PointerEventData eventData)
    {
        if (_rectTransform == null || eventData == null)
            return;

        var dragRoot = _dragRoot != null ? _dragRoot : transform.parent as RectTransform;

        if (dragRoot != null &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(
                dragRoot,
                eventData.position,
                eventData.pressEventCamera,
                out var worldPosition))
        {
            _rectTransform.position = worldPosition;
            return;
        }

        _rectTransform.position = eventData.position;
    }

    private static void SetActiveDrag(InventoryItem item)
    {
        if (_activeDraggedItem == item)
            return;

        _activeDraggedItem = item;
        DragStateChanged?.Invoke(true);
    }

    private static void ClearActiveDrag(InventoryItem item)
    {
        if (_activeDraggedItem != item)
            return;

        _activeDraggedItem = null;
        DragStateChanged?.Invoke(false);
    }
}
