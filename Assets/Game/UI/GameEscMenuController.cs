using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameEscMenuController : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private Button _saveAndExitButton;
    [SerializeField] private TMP_Text _saveAndExitLabel;
    [SerializeField] private string _saveAndExitLabelText = "SAVE AND EXIT";
    [SerializeField] private string _menuSceneName = "Menu";
    [SerializeField] private Key _toggleKey = Key.Escape;
    [SerializeField] private PlayerActivityKind _activityKind = PlayerActivityKind.GameMenu;

    private bool _isOpen;
    private bool _isExiting;

    private void Awake()
    {
        SetOpen(false);
        RefreshLabel();
    }

    private void OnEnable()
    {
        if (_saveAndExitButton != null)
            _saveAndExitButton.onClick.AddListener(SaveAndExit);

        GameLocalization.LanguageChanged += RefreshLabel;
        RefreshLabel();
    }

    private void OnDisable()
    {
        if (_saveAndExitButton != null)
            _saveAndExitButton.onClick.RemoveListener(SaveAndExit);

        GameLocalization.LanguageChanged -= RefreshLabel;

        if (!_isExiting)
            Close();
    }

    private void Update()
    {
        if (!WasTogglePressed() || _isExiting)
            return;

        if (_isOpen)
        {
            Close();
            return;
        }

        TryOpen();
    }

    private void TryOpen()
    {
        var activityManager = PlayerActivityManager.Instance;

        if (activityManager.HasActiveActivity && !activityManager.IsActiveOwner(this))
            return;

        if (!activityManager.TryActivate(_activityKind, this))
            return;

        SetOpen(true);
        FirstPersonPlayerController.instance?.DisablePlayerControl();
    }

    private void Close()
    {
        if (!_isOpen)
            return;

        SetOpen(false);
        PlayerActivityManager.Current?.Deactivate(this);
        FirstPersonPlayerController.instance?.EnablePlayerControl();
    }

    private void SetOpen(bool open)
    {
        _isOpen = open;

        if (_root != null && _root.activeSelf != open)
            _root.SetActive(open);
    }

    private void SaveAndExit()
    {
        if (_isExiting)
            return;

        _isExiting = true;

        if (_saveAndExitButton != null)
            _saveAndExitButton.interactable = false;

        SaveManager.EnsureInstance().SaveImmediate();

        PlayerActivityManager.Current?.Deactivate(this);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(_menuSceneName, LoadSceneMode.Single);
    }

    private void RefreshLabel()
    {
        GameLocalization.SetText(_saveAndExitLabel, _saveAndExitLabelText);
    }

    private bool WasTogglePressed()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard[_toggleKey].wasPressedThisFrame;
    }
}
