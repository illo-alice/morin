using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerDeathMenuController : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _exitLabel;
    [SerializeField] private Button _exitButton;
    [SerializeField] private string _titleTextKey = "YOU DIED";
    [SerializeField] private string _exitTextKey = "EXIT TO MENU";
    [SerializeField] private string _menuSceneName = "Menu";
    [SerializeField] private PlayerActivityKind _activityKind = PlayerActivityKind.Death;

    private PlayerHealth _playerHealth;
    private bool _isDead;

    private void Awake()
    {
        SetOpen(false);
        RefreshText();
    }

    private void OnEnable()
    {
        PlayerSpawner.PlayerSpawned += OnPlayerSpawned;
        GameLocalization.LanguageChanged += RefreshText;

        if (_exitButton != null)
            _exitButton.onClick.AddListener(ExitToMenu);

        if (PlayerSpawner.CurrentPlayer != null)
            OnPlayerSpawned(PlayerSpawner.CurrentPlayer);
        else if (PlayerGameObject.Value != null)
            OnPlayerSpawned(PlayerGameObject.Value);

        RefreshText();
    }

    private void OnDisable()
    {
        PlayerSpawner.PlayerSpawned -= OnPlayerSpawned;
        GameLocalization.LanguageChanged -= RefreshText;

        if (_exitButton != null)
            _exitButton.onClick.RemoveListener(ExitToMenu);

        UnbindPlayerHealth();
    }

    private void OnPlayerSpawned(GameObject player)
    {
        UnbindPlayerHealth();

        _playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;

        if (_playerHealth == null)
            return;

        _playerHealth.Died += OnPlayerDied;

        if (_playerHealth.IsDead)
            OnPlayerDied();
    }

    private void UnbindPlayerHealth()
    {
        if (_playerHealth != null)
            _playerHealth.Died -= OnPlayerDied;

        _playerHealth = null;
    }

    private void OnPlayerDied()
    {
        if (_isDead)
            return;

        _isDead = true;
        PlayerActivityManager.Instance.ForceActivate(_activityKind, this);
        FirstPersonPlayerController.instance?.DisablePlayerControl();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetOpen(true);
    }

    private void ExitToMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(_menuSceneName, LoadSceneMode.Single);
    }

    private void SetOpen(bool open)
    {
        if (_root != null && _root.activeSelf != open)
            _root.SetActive(open);
    }

    private void RefreshText()
    {
        GameLocalization.SetText(_titleText, _titleTextKey);
        GameLocalization.SetText(_exitLabel, _exitTextKey);
    }
}
