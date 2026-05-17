using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MenuButtonsManager : MonoBehaviour
{
    [SerializeField] private MenuButton[] _menuButtons;

    private readonly Dictionary<string, MenuButton> _buttonsById = new();

    private void Awake()
    {
        BuildRegistry();
    }

    public bool TryGetButton(string id, out MenuButton button)
    {
        if (_buttonsById.Count == 0)
            BuildRegistry();

        return _buttonsById.TryGetValue(id, out button);
    }

    public void AddListener(string id, UnityAction action)
    {
        if (!TryGetButton(id, out var button) || button.Button == null)
        {
            Debug.LogWarning($"Menu button with id '{id}' was not found.", this);
            return;
        }

        button.Button.onClick.AddListener(action);
    }

    public void RemoveListener(string id, UnityAction action)
    {
        if (!TryGetButton(id, out var button) || button.Button == null)
            return;

        button.Button.onClick.RemoveListener(action);
    }

    public void SetButtonActive(string id, bool active)
    {
        if (!TryGetButton(id, out var button))
            return;

        button.gameObject.SetActive(active);

        if (button.Button != null)
            button.Button.interactable = active;
    }

    public void ResetButtonsVisual()
    {
        if (_buttonsById.Count == 0)
            BuildRegistry();

        foreach (var button in _buttonsById.Values)
            button.ResetVisual();
    }

    private void BuildRegistry()
    {
        _buttonsById.Clear();

        if (_menuButtons == null || _menuButtons.Length == 0)
            _menuButtons = FindObjectsByType<MenuButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var menuButton in _menuButtons)
        {
            if (menuButton == null || string.IsNullOrWhiteSpace(menuButton.Id))
                continue;

            if (_buttonsById.ContainsKey(menuButton.Id))
                throw new InvalidOperationException($"Duplicate menu button id '{menuButton.Id}'.");

            _buttonsById.Add(menuButton.Id, menuButton);
        }
    }
}
