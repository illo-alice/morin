using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color selectedColor = new(0.5f, 0f, 0.31f, 1f);
    [SerializeField] private Color unselectedColor = new(1f, 1f, 1f, 0.39f);
    [SerializeField] private Transform itemRoot;
    [SerializeField] private InventoryItem inventoryItemView;

    private SlotData _slotData;
    private InventoryItem _currentItemView;
    private InventoryTooltip _tooltip;
    private bool _refreshQueued;
    private bool _isPointerInside;

    public SlotData SlotData => _slotData;

    public void Setup(SlotData slotData)
    {
        _slotData = slotData;
        RefreshVisualImmediate();
    }

    public void OnDrop(PointerEventData eventData)
    {
        HideTooltip();

        if (_slotData == null)
            return;

        var draggedItem = eventData.pointerDrag?.GetComponent<InventoryItem>();

        if (draggedItem == null)
            return;

        var sourceSlot = draggedItem.OwnerSlot;

        if (sourceSlot == null || sourceSlot == this || sourceSlot.SlotData == null)
            return;

        MoveFrom(sourceSlot, draggedItem);
    }

    public void RequestRefresh()
    {
        if (_refreshQueued)
            return;

        _refreshQueued = true;
        StartCoroutine(RefreshNextFrame());
    }

    public void RefreshVisualImmediate()
    {
        if (_slotData == null)
            return;

        if (_slotData.IsEmpty)
        {
            DestroyCurrentItemView();

            return;
        }

        EnsureItemView();

        if (_currentItemView == null)
            return;

        _currentItemView.SetOwnerSlot(this);
        _currentItemView.transform.SetParent(itemRoot, false);
        _currentItemView.transform.localPosition = Vector3.zero;
        _currentItemView.Setup(this);
    }

    public void Select()
    {
        if (backgroundImage != null)
            backgroundImage.color = selectedColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerInside = true;
        ShowTooltip(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerInside = false;
        HideTooltip();
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!_isPointerInside)
            return;

        if (_tooltip == null || !_tooltip.gameObject.activeSelf)
        {
            ShowTooltip(eventData);
            return;
        }

        _tooltip.SetPosition(eventData.position);
    }

    public void Deselect()
    {
        if (backgroundImage != null)
            backgroundImage.color = unselectedColor;
    }

    public void Configure(Image background, Transform root, InventoryItem itemView)
    {
        backgroundImage = background;
        itemRoot = root;
        inventoryItemView = itemView;

        if (inventoryItemView != null)
            inventoryItemView.gameObject.SetActive(false);
    }

    private void EnsureItemView()
    {
        if (_currentItemView != null)
            return;

        if (inventoryItemView == null)
            return;

        _currentItemView = Instantiate(inventoryItemView, itemRoot);
        _currentItemView.gameObject.SetActive(true);
    }

    private void DestroyCurrentItemView()
    {
        if (_currentItemView == null)
            return;

        Destroy(_currentItemView.gameObject);
        _currentItemView = null;
    }

    private void MoveFrom(InventorySlot sourceSlot, InventoryItem draggedItem)
    {
        var sourceData = sourceSlot.SlotData;
        var targetData = _slotData;

        if (sourceData.IsEmpty)
            return;

        if (targetData.IsEmpty)
        {
            if (!sourceData.TryTransferTo(targetData, sourceData.State.Count, out var transferredCount) || transferredCount <= 0)
                return;

            draggedItem.SetParentAfterDrag(sourceSlot.itemRoot);
            Destroy(draggedItem.gameObject);
            RequestRefresh();
            sourceSlot.RequestRefresh();
            return;
        }

        if (targetData.CanStackWith(sourceData.State.ItemContent))
        {
            sourceData.TryTransferTo(targetData, sourceData.State.Count, out _);
            draggedItem.SetParentAfterDrag(sourceSlot.itemRoot);
            Destroy(draggedItem.gameObject);
            RequestRefresh();
            sourceSlot.RequestRefresh();
            return;
        }

        sourceData.SwapWith(targetData);
        draggedItem.SetParentAfterDrag(sourceSlot.itemRoot);
        Destroy(draggedItem.gameObject);
        RequestRefresh();
        sourceSlot.RequestRefresh();
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        _refreshQueued = false;
        RefreshVisualImmediate();
    }

    private void ShowTooltip(PointerEventData eventData)
    {
        if (_slotData == null || _slotData.IsEmpty || eventData == null)
            return;

        _tooltip = InventoryTooltip.Instance;

        if (_tooltip == null)
            return;

        _tooltip.Show(_slotData.State.ItemContent, _slotData.State.Count, eventData.position);
    }

    private void HideTooltip()
    {
        if (_tooltip != null)
            _tooltip.Hide();
    }
}
