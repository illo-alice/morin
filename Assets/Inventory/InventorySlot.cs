using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour, IDropHandler
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color selectedColor = new(0.5f, 0f, 0.31f, 1f);
    [SerializeField] private Color unselectedColor = new(1f, 1f, 1f, 0.39f);
    [SerializeField] private Transform itemRoot;
    [SerializeField] private InventoryItem inventoryItemView;

    private SlotData _slotData;
    private InventoryItem _currentItemView;
    private bool _refreshQueued;

    public SlotData SlotData => _slotData;

    public void Setup(SlotData slotData)
    {
        _slotData = slotData;
        RefreshVisualImmediate();
    }

    public void OnDrop(PointerEventData eventData)
    {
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
            if (_currentItemView != null)
                _currentItemView.gameObject.SetActive(false);

            return;
        }

        if (_currentItemView == null)
            _currentItemView = inventoryItemView;

        if (_currentItemView == null)
            return;

        if (!_currentItemView.gameObject.activeSelf)
            _currentItemView.gameObject.SetActive(true);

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
        _currentItemView = itemView;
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

            sourceSlot._currentItemView = null;
            _currentItemView = draggedItem;
            draggedItem.SetOwnerSlot(this);
            draggedItem.SetParentAfterDrag(itemRoot);
            sourceSlot.RequestRefresh();
            RequestRefresh();
            return;
        }

        if (targetData.CanStackWith(sourceData.State.ItemData))
        {
            sourceData.TryTransferTo(targetData, sourceData.State.Count, out _);
            draggedItem.SetParentAfterDrag(sourceSlot.itemRoot);
            sourceSlot.RequestRefresh();
            RequestRefresh();
            return;
        }

        var targetView = _currentItemView;
        sourceData.SwapWith(targetData);
        sourceSlot._currentItemView = targetView;
        _currentItemView = draggedItem;

        if (targetView != null)
        {
            targetView.SetOwnerSlot(sourceSlot);
            targetView.SetParentAfterDrag(sourceSlot.itemRoot);
            targetView.transform.SetParent(sourceSlot.itemRoot, false);
            targetView.transform.localPosition = Vector3.zero;
        }

        draggedItem.SetOwnerSlot(this);
        draggedItem.SetParentAfterDrag(itemRoot);
        sourceSlot.RequestRefresh();
        RequestRefresh();
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        _refreshQueued = false;
        RefreshVisualImmediate();
    }
}
