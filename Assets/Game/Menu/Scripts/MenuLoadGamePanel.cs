using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class MenuLoadGamePanel : MonoBehaviour
{
    [SerializeField] private RectTransform _content;
    [SerializeField] private MenuSaveSlotView _slotPrefab;
    [SerializeField] private TextMeshProUGUI _emptyText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _deleteButton;
    [SerializeField] private Button _backButton;

    private readonly List<SaveSlotInfo> _saves = new();
    private readonly List<MenuSaveSlotView> _createdSlots = new();

    private UnityAction<SaveSlotInfo> _onPlay;
    private UnityAction _onBack;
    private int _selectedIndex = -1;

    private void OnEnable()
    {
        if (_playButton != null)
            _playButton.onClick.AddListener(PlaySelected);

        if (_deleteButton != null)
            _deleteButton.onClick.AddListener(DeleteSelected);

        if (_backButton != null)
            _backButton.onClick.AddListener(Back);
    }

    private void OnDisable()
    {
        if (_playButton != null)
            _playButton.onClick.RemoveListener(PlaySelected);

        if (_deleteButton != null)
            _deleteButton.onClick.RemoveListener(DeleteSelected);

        if (_backButton != null)
            _backButton.onClick.RemoveListener(Back);
    }

    public void Configure(UnityAction<SaveSlotInfo> onPlay, UnityAction onBack)
    {
        _onPlay = onPlay;
        _onBack = onBack;
    }

    public void Refresh()
    {
        _saves.Clear();
        _saves.AddRange(SaveSlotRegistry.GetSaves());
        _selectedIndex = _saves.Count > 0 ? 0 : -1;

        ClearSlots();

        for (var i = 0; i < _saves.Count; i++)
            CreateSlot(i);

        if (_emptyText != null)
            _emptyText.gameObject.SetActive(_saves.Count == 0);

        UpdateSelection();
    }

    private void CreateSlot(int index)
    {
        if (_slotPrefab == null || _content == null)
            return;

        var slot = Instantiate(_slotPrefab, _content);
        slot.name = $"Save {index + 1}";
        _createdSlots.Add(slot);
        slot.gameObject.SetActive(true);

        var capturedIndex = index;
        slot.Bind(_saves[index], index + 1, () => Select(capturedIndex));
    }

    private void Select(int index)
    {
        _selectedIndex = index;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        for (var i = 0; i < _createdSlots.Count; i++)
            _createdSlots[i].SetSelected(i == _selectedIndex);

        if (_playButton != null)
            _playButton.interactable = _selectedIndex >= 0 && _selectedIndex < _saves.Count;

        if (_deleteButton != null)
            _deleteButton.interactable = _selectedIndex >= 0 && _selectedIndex < _saves.Count;
    }

    private void PlaySelected()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _saves.Count)
            return;

        _onPlay?.Invoke(_saves[_selectedIndex]);
    }

    private async void DeleteSelected()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _saves.Count)
            return;

        var selectedSave = _saves[_selectedIndex];

        if (!G.TryGet<IMessageBox>(out var messageBox))
            return;

        var answer = await messageBox.Show("Delete selected save?");

        if (answer != MessageBox.Answer.Ok)
            return;

        SaveSlotRegistry.DeleteSave(selectedSave);
        Refresh();
    }

    private void Back()
    {
        _onBack?.Invoke();
    }

    private void ClearSlots()
    {
        for (var i = 0; i < _createdSlots.Count; i++)
        {
            if (_createdSlots[i] != null)
                Destroy(_createdSlots[i].gameObject);
        }

        _createdSlots.Clear();
    }
}
