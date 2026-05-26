using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MenuInputBindingCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _actionText;
    [SerializeField] private TextMeshProUGUI _mapText;
    [SerializeField] private TextMeshProUGUI _bindingText;
    [SerializeField] private Button _button;

    private InputAction _action;
    private int _bindingIndex;
    private UnityAction<MenuInputBindingCard> _onClicked;
    private UnityAction _buttonAction;

    public InputAction Action => _action;
    public int BindingIndex => _bindingIndex;

    private void OnValidate()
    {
        if (_button == null)
            _button = GetComponent<Button>();
    }

    private void OnDestroy()
    {
        ClearClick();
    }

    public void Bind(InputAction action, int bindingIndex, UnityAction<MenuInputBindingCard> onClicked)
    {
        _action = action;
        _bindingIndex = bindingIndex;
        _onClicked = onClicked;

        if (_actionText != null)
            _actionText.text = GameLocalization.Translate(GetActionLabel(action, bindingIndex));

        if (_mapText != null)
            _mapText.text = action?.actionMap != null ? GameLocalization.Translate(action.actionMap.name) : string.Empty;

        RefreshBindingText();
        SetListening(false);
        SetClick();
    }

    public void RefreshBindingText()
    {
        if (_bindingText == null || _action == null)
            return;

        _bindingText.text = _action.GetBindingDisplayString(
            _bindingIndex,
            InputBinding.DisplayStringOptions.DontIncludeInteractions);
    }

    public void SetListening(bool listening)
    {
        if (_bindingText != null && listening)
            _bindingText.text = GameLocalization.Translate("PRESS KEY");

        if (_button != null)
            _button.interactable = !listening;
    }

    private void SetClick()
    {
        ClearClick();

        if (_button == null)
            _button = GetComponent<Button>();

        if (_button == null)
            return;

        _buttonAction = () => _onClicked?.Invoke(this);
        _button.onClick.AddListener(_buttonAction);
    }

    private void ClearClick()
    {
        if (_buttonAction != null && _button != null)
            _button.onClick.RemoveListener(_buttonAction);

        _buttonAction = null;
    }

    private static string GetActionLabel(InputAction action, int bindingIndex)
    {
        if (action == null)
            return string.Empty;

        var label = action.name;

        if (bindingIndex >= 0 && bindingIndex < action.bindings.Count)
        {
            var binding = action.bindings[bindingIndex];

            if (binding.isPartOfComposite && !string.IsNullOrWhiteSpace(binding.name))
                label = $"{label} / {binding.name}";
        }

        return label;
    }
}
