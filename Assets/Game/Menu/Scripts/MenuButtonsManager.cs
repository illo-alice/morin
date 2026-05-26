using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MenuButtonsManager : MonoBehaviour
{
    [SerializeField] private MenuButton[] _menuButtons;

    private readonly Dictionary<string, List<MenuButton>> _buttonsById = new();

    private void Awake()
    {
        BuildRegistry();
    }

    public bool TryGetButton(string id, out MenuButton button)
    {
        if (_buttonsById.Count == 0)
            BuildRegistry();

        button = null;

        return _buttonsById.TryGetValue(id, out var buttons) &&
               TryGetFirstValidButton(buttons, out button);
    }

    public void AddListener(string id, UnityAction action)
    {
        if (!TryGetButtons(id, out var buttons))
        {
            Debug.LogWarning($"Menu button with id '{id}' was not found.", this);
            return;
        }

        for (var i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null && buttons[i].Button != null)
                buttons[i].Button.onClick.AddListener(action);
        }
    }

    public void RemoveListener(string id, UnityAction action)
    {
        if (!TryGetButtons(id, out var buttons))
            return;

        for (var i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null && buttons[i].Button != null)
                buttons[i].Button.onClick.RemoveListener(action);
        }
    }

    public void SetButtonActive(string id, bool active)
    {
        if (!TryGetButtons(id, out var buttons))
            return;

        for (var i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];

            if (button == null)
                continue;

            button.gameObject.SetActive(active);

            if (button.Button != null)
                button.Button.interactable = active;
        }
    }

    public void ResetButtonsVisual()
    {
        if (_buttonsById.Count == 0)
            BuildRegistry();

        foreach (var buttons in _buttonsById.Values)
        {
            for (var i = 0; i < buttons.Count; i++)
            {
                if (buttons[i] != null)
                    buttons[i].ResetVisual();
            }
        }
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

            if (!_buttonsById.TryGetValue(menuButton.Id, out var buttons))
            {
                buttons = new List<MenuButton>();
                _buttonsById.Add(menuButton.Id, buttons);
            }

            buttons.Add(menuButton);
        }
    }

    private bool TryGetButtons(string id, out List<MenuButton> buttons)
    {
        if (_buttonsById.Count == 0)
            BuildRegistry();

        return _buttonsById.TryGetValue(id, out buttons) && buttons.Count > 0;
    }

    private static bool TryGetFirstValidButton(List<MenuButton> buttons, out MenuButton button)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null)
                continue;

            button = buttons[i];
            return true;
        }

        button = null;
        return false;
    }
}
