using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public sealed class MenuSettingsPanel : MonoBehaviour
{
    private const int SoundPageIndex = 0;
    private const int BindsPageIndex = 1;
    private const int LanguagePageIndex = 2;
    private const string ResetButtonTextKey = "RESET";
    private static readonly HashSet<string> RebindableGameplayActions = new()
    {
        "Move",
        "Interact",
        "Jump",
        "Previous",
        "Next",
        "Sprint",
        "ToggleMap",
        "ToggleBackpack",
        "ToggleInventory",
        "Shoot",
        "ToggleSpiritCatcherMode"
    };

    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private TextMeshProUGUI _categoryText;
    [SerializeField] private Button _previousCategoryButton;
    [SerializeField] private Button _nextCategoryButton;
    [SerializeField] private GameObject _soundPage;
    [SerializeField] private GameObject _bindsPage;
    [SerializeField] private Transform _content;
    [SerializeField] private MenuInputBindingCard _cardPrefab;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _resetButton;

    private readonly List<MenuInputBindingCard> _cards = new();
    private InputActionRebindingExtensions.RebindingOperation _rebindingOperation;
    private MenuInputBindingCard _activeCard;
    private UnityAction _backAction;
    private UnityAction _resetAction;
    private UnityAction _previousCategoryAction;
    private UnityAction _nextCategoryAction;
    private UnityAction _onBack;
    private int _pageIndex;
    private bool _activeActionWasEnabled;

    private void Awake()
    {
        if (_inputActions != null)
            InputBindingOverrideStore.LoadInto(_inputActions);

        if (_cardPrefab != null)
            _cardPrefab.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        BindButtons();
        ShowPage(_pageIndex);
    }

    private void OnDisable()
    {
        CancelRebind();
    }

    private void OnDestroy()
    {
        CancelRebind();
        ClearButtons();
    }

    public void Configure(UnityAction onBack)
    {
        _onBack = onBack;
        BindButtons();
    }

    public void Refresh()
    {
        ClearCards();

        if (_inputActions == null)
            return;

        InputBindingOverrideStore.LoadInto(_inputActions);

        foreach (var map in _inputActions.actionMaps)
        {
            if (map.name != "Player")
                continue;

            foreach (var action in map.actions)
            {
                if (!RebindableGameplayActions.Contains(action.name))
                    continue;

                for (var i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];

                    if (binding.isComposite || !IsPcBinding(binding))
                        continue;

                    CreateCard(action, i);
                }
            }
        }
    }

    private void CreateCard(InputAction action, int bindingIndex)
    {
        if (_content == null || _cardPrefab == null)
            return;

        var card = Instantiate(_cardPrefab, _content);
        card.gameObject.SetActive(true);
        card.Bind(action, bindingIndex, StartRebind);
        _cards.Add(card);
    }

    private void StartRebind(MenuInputBindingCard card)
    {
        if (card == null || card.Action == null)
            return;

        CancelRebind();

        _activeCard = card;
        _activeCard.SetListening(true);
        _activeActionWasEnabled = card.Action.enabled;

        if (_activeActionWasEnabled)
            card.Action.Disable();

        _rebindingOperation = card.Action.PerformInteractiveRebinding(card.BindingIndex)
            .WithControlsExcluding("<Gamepad>")
            .WithControlsExcluding("<Joystick>")
            .WithControlsExcluding("<Touchscreen>")
            .WithControlsExcluding("<XRController>")
            .WithControlsExcluding("<Pointer>/position")
            .WithControlsExcluding("<Pointer>/delta")
            .WithControlsExcluding("<Pointer>/scroll")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithControlsExcluding("<Pen>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnCancel(_ => FinishRebind(false))
            .OnComplete(_ => FinishRebind(true));

        _rebindingOperation.Start();
    }

    private void FinishRebind(bool save)
    {
        if (_activeActionWasEnabled && _activeCard?.Action != null)
            _activeCard.Action.Enable();

        if (save)
            InputBindingOverrideStore.SaveFrom(_inputActions);

        _activeCard?.RefreshBindingText();
        _activeCard?.SetListening(false);
        _activeCard = null;
        _activeActionWasEnabled = false;

        _rebindingOperation?.Dispose();
        _rebindingOperation = null;
    }

    private void CancelRebind()
    {
        if (_rebindingOperation == null)
            return;

        _rebindingOperation.Cancel();
    }

    private void ResetBindings()
    {
        CancelRebind();
        InputBindingOverrideStore.Clear(_inputActions);
        Refresh();
    }

    private void OnResetOrLanguageButtonClicked()
    {
        if (_pageIndex == LanguagePageIndex)
        {
            ToggleLanguage();
            return;
        }

        ResetBindings();
    }

    private void ToggleLanguage()
    {
        var nextLanguage = GameLocalization.Language == GameLanguage.Russian
            ? GameLanguage.English
            : GameLanguage.Russian;

        GameLocalization.SetLanguage(nextLanguage);
        ShowPage(_pageIndex);
    }

    private void BindButtons()
    {
        ClearButtons();

        if (_previousCategoryButton != null)
        {
            _previousCategoryAction = ShowPreviousPage;
            _previousCategoryButton.onClick.AddListener(_previousCategoryAction);
        }

        if (_nextCategoryButton != null)
        {
            _nextCategoryAction = ShowNextPage;
            _nextCategoryButton.onClick.AddListener(_nextCategoryAction);
        }

        if (_backButton != null)
        {
            _backAction = () => _onBack?.Invoke();
            _backButton.onClick.AddListener(_backAction);
        }

        if (_resetButton != null)
        {
            _resetAction = OnResetOrLanguageButtonClicked;
            _resetButton.onClick.AddListener(_resetAction);
        }
    }

    private void ClearButtons()
    {
        if (_backAction != null && _backButton != null)
            _backButton.onClick.RemoveListener(_backAction);

        if (_resetAction != null && _resetButton != null)
            _resetButton.onClick.RemoveListener(_resetAction);

        if (_previousCategoryAction != null && _previousCategoryButton != null)
            _previousCategoryButton.onClick.RemoveListener(_previousCategoryAction);

        if (_nextCategoryAction != null && _nextCategoryButton != null)
            _nextCategoryButton.onClick.RemoveListener(_nextCategoryAction);

        _backAction = null;
        _resetAction = null;
        _previousCategoryAction = null;
        _nextCategoryAction = null;
    }

    private void ClearCards()
    {
        for (var i = 0; i < _cards.Count; i++)
        {
            if (_cards[i] != null)
                Destroy(_cards[i].gameObject);
        }

        _cards.Clear();
    }

    private static bool IsPcBinding(InputBinding binding)
    {
        var path = binding.effectivePath;

        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (IsNonPcPath(path))
            return false;

        var groups = binding.groups;

        if (!string.IsNullOrWhiteSpace(groups) && !groups.Contains("Keyboard&Mouse"))
            return false;

        return path.Contains("<Keyboard>")
               || path.Contains("<Mouse>/leftButton")
               || path.Contains("<Mouse>/rightButton")
               || path.Contains("<Mouse>/middleButton");
    }

    private static bool IsNonPcPath(string path)
    {
        return path.Contains("<Gamepad>")
               || path.Contains("<Joystick>")
               || path.Contains("<Touchscreen>")
               || path.Contains("<XRController>");
    }

    private void ShowPreviousPage()
    {
        ShowPage(_pageIndex - 1);
    }

    private void ShowNextPage()
    {
        ShowPage(_pageIndex + 1);
    }

    private void ShowPage(int pageIndex)
    {
        _pageIndex = WrapPageIndex(pageIndex);

        if (_soundPage != null)
            _soundPage.SetActive(_pageIndex == SoundPageIndex);

        if (_bindsPage != null)
            _bindsPage.SetActive(_pageIndex == BindsPageIndex);

        if (_categoryText != null)
            GameLocalization.SetText(_categoryText, GetCategoryTitle());

        if (_resetButton != null)
        {
            _resetButton.gameObject.SetActive(_pageIndex == BindsPageIndex || _pageIndex == LanguagePageIndex);
            SetButtonText(_resetButton, _pageIndex == LanguagePageIndex ? GetLanguageButtonText() : ResetButtonTextKey);
        }

        if (_pageIndex == BindsPageIndex)
            Refresh();
        else
            ClearCards();
    }

    private static int WrapPageIndex(int pageIndex)
    {
        if (pageIndex < SoundPageIndex)
            return LanguagePageIndex;

        if (pageIndex > LanguagePageIndex)
            return SoundPageIndex;

        return pageIndex;
    }

    private string GetCategoryTitle()
    {
        if (_pageIndex == SoundPageIndex)
            return "SOUND";

        if (_pageIndex == BindsPageIndex)
            return "BINDS";

        return GameLocalization.Language == GameLanguage.Russian
            ? "LANGUAGE: RUSSIAN"
            : "LANG: EN";
    }

    private string GetLanguageButtonText()
    {
        return GameLocalization.Language == GameLanguage.Russian ? "ENGLISH" : "RUSSIAN";
    }

    private static void SetButtonText(Button button, string text)
    {
        var label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;

        if (label != null)
            GameLocalization.SetText(label, text);
    }
}
