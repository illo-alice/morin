using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [SerializeField] private List<InventorySlot> uiSlots = new();
    [SerializeField, Min(0.01f)] private float scrollThreshold = 0.5f;
    [SerializeField, Min(0)] private int startingSlotIndex;
    [SerializeField, Min(0)] private int endSlotIndex = 8;

    private readonly List<SlotData> _inventoryData = new();
    private InputSystem_Actions _input;
    private int _selectedSlotIndex = -1;
    private float _scrollAccumulator;

    public IReadOnlyList<SlotData> InventoryData => _inventoryData;
    public int SelectedSlotIndex => _selectedSlotIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeSlots();
    }

    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();
        _input.UI.ScrollWheel.performed -= OnScroll;
        _input.UI.ScrollWheel.performed += OnScroll;
        _input.UI.Enable();
    }

    private void OnDisable()
    {
        if (_input == null)
            return;

        _input.UI.ScrollWheel.performed -= OnScroll;
        _input.UI.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        _input?.Dispose();
        _input = null;
    }

    public void SetSlots(List<InventorySlot> slots)
    {
        uiSlots = slots ?? new List<InventorySlot>();
        endSlotIndex = Mathf.Max(0, uiSlots.Count - 1);
        InitializeSlots();
    }

    public bool AddItem(IHasItemData hasItemData, int count = 1)
    {
        return hasItemData != null && AddItem(hasItemData.ItemData, count, out _);
    }

    public bool AddItem(IItemData itemData, int count = 1)
    {
        return AddItem(itemData, count, out _);
    }

    public bool AddItem(IItemData itemData, int count, out int addedCount)
    {
        addedCount = 0;

        if (itemData == null || count <= 0)
            return false;

        var remaining = count;

        for (var i = 0; i < _inventoryData.Count; i++)
        {
            if (_inventoryData[i].IsEmpty || !_inventoryData[i].CanStackWith(itemData))
                continue;

            TryAddToSlot(_inventoryData[i], itemData, ref remaining, ref addedCount);
        }

        for (var i = 0; i < _inventoryData.Count; i++)
        {
            if (!_inventoryData[i].IsEmpty)
                continue;

            TryAddToSlot(_inventoryData[i], itemData, ref remaining, ref addedCount);
        }

        if (addedCount > 0)
            RefreshAllSlots();

        return remaining == 0;
    }

    public void RefreshAllSlots()
    {
        for (var i = 0; i < uiSlots.Count; i++)
            uiSlots[i].RefreshVisualImmediate();
    }

    public void SelectSlot(int index)
    {
        if (index < startingSlotIndex || index > endSlotIndex || index < 0 || index >= uiSlots.Count)
            return;

        if (_selectedSlotIndex >= 0 && _selectedSlotIndex < uiSlots.Count)
        {
            _inventoryData[_selectedSlotIndex].Deselect();
            uiSlots[_selectedSlotIndex].Deselect();
        }

        _selectedSlotIndex = index;
        _inventoryData[_selectedSlotIndex].Select();
        uiSlots[_selectedSlotIndex].Select();
    }

    public void SelectNextSlot()
    {
        if (uiSlots.Count == 0)
            return;

        var next = _selectedSlotIndex + 1;

        if (next > endSlotIndex || next >= uiSlots.Count)
            next = startingSlotIndex;

        SelectSlot(next);
    }

    public void SelectPreviousSlot()
    {
        if (uiSlots.Count == 0)
            return;

        var previous = _selectedSlotIndex - 1;

        if (previous < startingSlotIndex)
            previous = Mathf.Min(endSlotIndex, uiSlots.Count - 1);

        SelectSlot(previous);
    }

    public bool TryGetSelectedItemData(out IItemData itemData)
    {
        itemData = null;

        if (_selectedSlotIndex < 0 || _selectedSlotIndex >= _inventoryData.Count)
            return false;

        var slot = _inventoryData[_selectedSlotIndex];

        if (slot.IsEmpty)
            return false;

        itemData = slot.State.ItemData;
        return itemData != null;
    }

    public bool TryUseSelectedItem(out IItemData itemData)
    {
        itemData = null;

        if (_selectedSlotIndex < 0 || _selectedSlotIndex >= _inventoryData.Count)
            return false;

        var slot = _inventoryData[_selectedSlotIndex];

        if (slot.IsEmpty)
            return false;

        itemData = slot.State.ItemData;

        if (!slot.TryRemove(1, out var removedCount) || removedCount <= 0)
        {
            itemData = null;
            return false;
        }

        RefreshAllSlots();
        return true;
    }

    private void InitializeSlots()
    {
        _selectedSlotIndex = -1;
        _inventoryData.Clear();

        for (var i = 0; i < uiSlots.Count; i++)
        {
            var slotData = new SlotData();
            _inventoryData.Add(slotData);
            uiSlots[i].Setup(slotData);
        }

        endSlotIndex = Mathf.Clamp(endSlotIndex, 0, Mathf.Max(0, uiSlots.Count - 1));

        if (uiSlots.Count > 0)
            SelectSlot(Mathf.Clamp(startingSlotIndex, 0, uiSlots.Count - 1));
    }

    private static void TryAddToSlot(SlotData slot, IItemData itemData, ref int remaining, ref int addedCount)
    {
        if (remaining <= 0 || slot == null)
            return;

        if (!slot.TryAddItem(itemData, out var newRemaining, remaining))
            return;

        addedCount += remaining - newRemaining;
        remaining = newRemaining;
    }

    private void OnScroll(InputAction.CallbackContext context)
    {
        var delta = context.ReadValue<Vector2>().y;

        if (Mathf.Approximately(delta, 0f))
            return;

        var threshold = Mathf.Max(0.01f, scrollThreshold);
        _scrollAccumulator += delta;

        while (_scrollAccumulator >= threshold)
        {
            SelectPreviousSlot();
            _scrollAccumulator -= threshold;
        }

        while (_scrollAccumulator <= -threshold)
        {
            SelectNextSlot();
            _scrollAccumulator += threshold;
        }
    }
}
