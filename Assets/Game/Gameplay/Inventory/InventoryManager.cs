using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryManager : MonoBehaviour
{
    [Serializable]
    private class StartingSlotItem
    {
        [SerializeField, Min(0)] private int slotIndex;
        [SerializeField] private CMSContentDefinition itemContent;
        [SerializeField, Min(1)] private int count = 1;

        public int SlotIndex => slotIndex;
        public int Count => Mathf.Max(1, count);
        public CMSContent ItemContent => itemContent != null ? itemContent.Build() : null;
        public UnityEngine.Object Source => itemContent;
    }

    public static InventoryManager Instance => G.TryGet<InventoryManager>(out var instance) ? instance : null;
    public event Action<CMSContent> SelectedItemChanged;

    [SerializeField] private List<InventorySlot> uiSlots = new();
    [SerializeField] private List<StartingSlotItem> startingItems = new();
    [SerializeField, Min(0.01f)] private float scrollThreshold = 0.5f;
    [SerializeField, Min(0)] private int startingSlotIndex;
    [SerializeField, Min(0)] private int endSlotIndex = 8;

    private readonly List<SlotData> _inventoryData = new();
    private InputSystem_Actions _input;
    private int _selectedSlotIndex = -1;
    private float _scrollAccumulator;
    private bool _hasActiveActivity;

    public IReadOnlyList<SlotData> InventoryData => _inventoryData;
    public int SelectedSlotIndex => _selectedSlotIndex;
    public CMSContent SelectedItemContent
    {
        get
        {
            if (_selectedSlotIndex < 0 || _selectedSlotIndex >= _inventoryData.Count)
                return null;

            var slot = _inventoryData[_selectedSlotIndex];
            return slot.IsEmpty ? null : slot.State.ItemContent;
        }
    }

    private void Awake()
    {
        if (G.TryGet<InventoryManager>(out var instance) && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        G.Register(this);
        InitializeSlots();
    }

    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();
        _input.UI.ScrollWheel.performed -= OnScroll;
        _input.UI.ScrollWheel.performed += OnScroll;
        _input.UI.SelectSlot1.performed -= OnSelectSlot1;
        _input.UI.SelectSlot1.performed += OnSelectSlot1;
        _input.UI.SelectSlot2.performed -= OnSelectSlot2;
        _input.UI.SelectSlot2.performed += OnSelectSlot2;
        _input.UI.SelectSlot3.performed -= OnSelectSlot3;
        _input.UI.SelectSlot3.performed += OnSelectSlot3;
        _input.UI.Enable();

        SubscribeActivityManager();
    }

    private void OnDisable()
    {
        if (_input == null)
            return;

        _input.UI.ScrollWheel.performed -= OnScroll;
        _input.UI.SelectSlot1.performed -= OnSelectSlot1;
        _input.UI.SelectSlot2.performed -= OnSelectSlot2;
        _input.UI.SelectSlot3.performed -= OnSelectSlot3;
        _input.UI.Disable();

        UnsubscribeActivityManager();
    }

    private void OnDestroy()
    {
        G.Unregister(this);

        _input?.Disable();
        _input?.Dispose();
        _input = null;
    }

    public void SetSlots(List<InventorySlot> slots)
    {
        uiSlots = slots ?? new List<InventorySlot>();
        endSlotIndex = Mathf.Max(0, uiSlots.Count - 1);
        InitializeSlots();
    }

    public bool AddItem(IHasItemContent hasItemContent, int count = 1)
    {
        return hasItemContent != null && AddItem(hasItemContent.ItemContent, count, out _);
    }

    public bool AddItem(CMSContent itemContent, int count = 1)
    {
        return AddItem(itemContent, count, out _);
    }

    public bool AddItem(CMSContent itemContent, int count, out int addedCount)
    {
        addedCount = 0;

        if (itemContent == null || !itemContent.Has<IItemStackFeature>() || count <= 0)
            return false;

        var remaining = count;

        for (var i = 0; i < _inventoryData.Count; i++)
        {
            if (_inventoryData[i].IsEmpty || !_inventoryData[i].CanStackWith(itemContent))
                continue;

            TryAddToSlot(_inventoryData[i], itemContent, ref remaining, ref addedCount);
        }

        for (var i = 0; i < _inventoryData.Count; i++)
        {
            if (!_inventoryData[i].IsEmpty)
                continue;

            TryAddToSlot(_inventoryData[i], itemContent, ref remaining, ref addedCount);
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
        SelectSlot(index, false);
    }

    public void ForceSelectSlot(int index)
    {
        SelectSlot(index, true);
    }

    private void SelectSlot(int index, bool force)
    {
        if (index < startingSlotIndex || index > endSlotIndex || index < 0 || index >= uiSlots.Count)
            return;

        if (!force && !CanChangeSelectedSlot())
            return;

        if (_selectedSlotIndex >= 0 && _selectedSlotIndex < uiSlots.Count)
        {
            _inventoryData[_selectedSlotIndex].Deselect();
            uiSlots[_selectedSlotIndex].Deselect();
        }

        _selectedSlotIndex = index;
        _inventoryData[_selectedSlotIndex].Select();
        uiSlots[_selectedSlotIndex].Select();
        NotifySelectedItemChanged();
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

    public bool TryGetSelectedItemContent(out CMSContent itemContent)
    {
        itemContent = null;

        if (_selectedSlotIndex < 0 || _selectedSlotIndex >= _inventoryData.Count)
            return false;

        var slot = _inventoryData[_selectedSlotIndex];

        if (slot.IsEmpty)
            return false;

        itemContent = slot.State.ItemContent;
        return itemContent != null;
    }

    public bool TryUseSelectedItem(out CMSContent itemContent)
    {
        itemContent = null;

        if (_selectedSlotIndex < 0 || _selectedSlotIndex >= _inventoryData.Count)
            return false;

        var slot = _inventoryData[_selectedSlotIndex];

        if (slot.IsEmpty)
            return false;

        itemContent = slot.State.ItemContent;

        if (!slot.TryRemove(1, out var removedCount) || removedCount <= 0)
        {
            itemContent = null;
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
            slotData.State.Changed += OnSlotStateChanged;
            uiSlots[i].Setup(slotData);
        }

        endSlotIndex = Mathf.Clamp(endSlotIndex, 0, Mathf.Max(0, uiSlots.Count - 1));
        ApplyStartingItems();

        if (uiSlots.Count > 0)
            SelectSlot(Mathf.Clamp(startingSlotIndex, 0, uiSlots.Count - 1), true);
    }

    private void ApplyStartingItems()
    {
        if (startingItems == null)
            return;

        for (var i = 0; i < startingItems.Count; i++)
        {
            var startingItem = startingItems[i];

            if (startingItem == null)
                continue;

            if (startingItem.SlotIndex < 0 || startingItem.SlotIndex >= _inventoryData.Count)
            {
                Debug.LogWarning($"{nameof(InventoryManager)} starting item has invalid slot index {startingItem.SlotIndex}.", this);
                continue;
            }

            var itemContent = startingItem.ItemContent;

            if (itemContent == null || !itemContent.Has<IItemStackFeature>())
            {
                if (startingItem.Source != null)
                    Debug.LogWarning($"{nameof(InventoryManager)} starting item content must have {nameof(IItemStackFeature)} feature.", startingItem.Source);

                continue;
            }

            var slot = _inventoryData[startingItem.SlotIndex];

            if (!slot.TryAddItem(itemContent, out var remainingCount, startingItem.Count))
                continue;

            if (remainingCount > 0)
            {
                Debug.LogWarning(
                    $"{nameof(InventoryManager)} could not fit {remainingCount} of {GetContentName(itemContent)} into slot {startingItem.SlotIndex}.",
                    this);
            }
        }

        RefreshAllSlots();
    }

    private static void TryAddToSlot(SlotData slot, CMSContent itemContent, ref int remaining, ref int addedCount)
    {
        if (remaining <= 0 || slot == null)
            return;

        if (!slot.TryAddItem(itemContent, out var newRemaining, remaining))
            return;

        addedCount += remaining - newRemaining;
        remaining = newRemaining;
    }

    private static string GetContentName(CMSContent content)
    {
        if (content == null)
            return "Item";

        return content.TryGet<IContentDisplayFeature>(out var display) &&
               !string.IsNullOrWhiteSpace(display.DisplayName)
            ? display.DisplayName
            : content.Id;
    }

    private void OnScroll(InputAction.CallbackContext context)
    {
        if (!CanChangeSelectedSlot())
        {
            _scrollAccumulator = 0f;
            return;
        }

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

    private void OnSelectSlot1(InputAction.CallbackContext context)
    {
        SelectSlot(startingSlotIndex);
    }

    private void OnSelectSlot2(InputAction.CallbackContext context)
    {
        SelectSlot(startingSlotIndex + 1);
    }

    private void OnSelectSlot3(InputAction.CallbackContext context)
    {
        SelectSlot(startingSlotIndex + 2);
    }

    private bool CanChangeSelectedSlot()
    {
        return !_hasActiveActivity;
    }

    private void SubscribeActivityManager()
    {
        var manager = PlayerActivityManager.Instance;
        _hasActiveActivity = manager.HasActiveActivity;
        manager.OnActiveActivityChanged.RemoveListener(OnActiveActivityChanged);
        manager.OnActiveActivityChanged.AddListener(OnActiveActivityChanged);
    }

    private void UnsubscribeActivityManager()
    {
        if (!PlayerActivityManager.HasInstance)
            return;

        PlayerActivityManager.Current.OnActiveActivityChanged.RemoveListener(OnActiveActivityChanged);
    }

    private void OnActiveActivityChanged(PlayerActivityKind activityKind)
    {
        _hasActiveActivity = activityKind != PlayerActivityKind.None;

        if (_hasActiveActivity)
            _scrollAccumulator = 0f;
    }

    private void OnSlotStateChanged()
    {
        NotifySelectedItemChanged();
    }

    private void NotifySelectedItemChanged()
    {
        SelectedItemChanged?.Invoke(SelectedItemContent);
    }
}
