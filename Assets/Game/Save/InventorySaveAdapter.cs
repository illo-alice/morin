using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class InventorySaveAdapter : MonoBehaviour, ISaveable, ISaveKeyProvider, IRoutineBootable
{
    [SerializeField] private int _bootSequenceNumber = 10;
    [SerializeField] private bool _loadDuringBoot = true;

    public int BootSequenceNumber => _bootSequenceNumber;
    public string SaveKey => "player.inventory";

    public IEnumerator Boot(Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Loading inventory"));

        if (_loadDuringBoot && SaveManager.Instance != null)
        {
            if (!SaveManager.Instance.TryRestore(this))
                SpiritCatcherShoot.RestoreSavedSpirits(null);
        }

        onProgress?.Invoke(new BootProgress(1f, "Inventory loaded"));
        yield return null;
    }

    public bool TryCaptureSave(out string json)
    {
        var inventory = InventoryManager.Instance;

        if (inventory == null)
        {
            json = null;
            return false;
        }

        var state = new State
        {
            selectedSlotIndex = inventory.SelectedSlotIndex,
            slots = new List<SlotState>(inventory.InventoryData.Count),
            capturedSpirits = SpiritCatcherShoot.CaptureSavedSpirits()
        };

        for (var i = 0; i < inventory.InventoryData.Count; i++)
        {
            var slot = inventory.InventoryData[i];
            IngredientSaveUtility.TryCapture(slot.IsEmpty ? null : slot.State.ItemContent, out var ingredientSnapshot);
            state.slots.Add(new SlotState
            {
                itemId = slot.IsEmpty ? null : slot.State.ItemContent.Id,
                count = slot.IsEmpty ? 0 : slot.State.Count,
                ingredientSnapshot = ingredientSnapshot
            });
        }

        json = JsonUtility.ToJson(state);
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        var inventory = InventoryManager.Instance;

        if (inventory == null)
            return;

        var state = JsonUtility.FromJson<State>(json);
        SpiritCatcherShoot.RestoreSavedSpirits(state.capturedSpirits);

        var slots = inventory.InventoryData;
        var count = Mathf.Min(slots.Count, state.slots?.Count ?? 0);

        for (var i = 0; i < slots.Count; i++)
            slots[i].State.Clear();

        for (var i = 0; i < count; i++)
        {
            var savedSlot = state.slots[i];

            if (string.IsNullOrEmpty(savedSlot.itemId) || savedSlot.count <= 0)
                continue;

            if (TryResolveSavedContent(savedSlot, out var content))
            {
                if (content.Has<IItemStackFeature>())
                    slots[i].State.Set(content, savedSlot.count);
            }
        }

        inventory.RefreshAllSlots();
        inventory.ForceSelectSlot(Mathf.Clamp(state.selectedSlotIndex, 0, Mathf.Max(0, slots.Count - 1)));
    }

    private static bool TryResolveSavedContent(SlotState savedSlot, out CMSContent content)
    {
        content = null;

        if (savedSlot == null || string.IsNullOrWhiteSpace(savedSlot.itemId))
            return false;

        if (CMS.TryGet(savedSlot.itemId, out content))
            return true;

        return IngredientSaveUtility.TryResolveContent(savedSlot.itemId, savedSlot.ingredientSnapshot, out content, out _);
    }

    [Serializable]
    private sealed class State
    {
        public int selectedSlotIndex;
        public List<SlotState> slots = new();
        public List<int> capturedSpirits = new();
    }

    [Serializable]
    private sealed class SlotState
    {
        public string itemId;
        public int count;
        public IngredientSaveData ingredientSnapshot;
    }
}
