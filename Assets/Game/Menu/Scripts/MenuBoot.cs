using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class MenuBoot : MonoBehaviour
{
    private const string MenuMusicId = "menu_theme";

    [Header("Input")]
    [SerializeField] private bool _startOnSubmit = true;

    [Header("Intro")]
    [SerializeField] private GameObject _introText;
    [SerializeField] private Animator _doorsAnimator;
    [SerializeField] private string _openDoorsTrigger = "open";
    [SerializeField] private string _openDoorsState = "StartMenu";

    [Header("Camera")]
    [SerializeField] private Transform _camera;
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private float _cameraMoveDuration = 3f;

    [Header("Panels")]
    [SerializeField] private MenuPanelSwitcher _panelSwitcher;

    private InputSystem_Actions _actions;
    private Tween _cameraTween;
    private bool _started;
    private static bool s_wasStartedBySubmit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionState()
    {
        s_wasStartedBySubmit = false;
    }

    private void Awake()
    {
        _actions = new InputSystem_Actions();

        if (_panelSwitcher == null)
            _panelSwitcher = FindFirstObjectByType<MenuPanelSwitcher>();
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (s_wasStartedBySubmit)
        {
            ShowMenuImmediately();
            return;
        }

        _actions.UI.Enable();

        if (_startOnSubmit)
            _actions.UI.Submit.started += StartMenu;
    }

    private void OnDisable()
    {
        if (_actions == null)
            return;

        if (_startOnSubmit)
            _actions.UI.Submit.started -= StartMenu;

        _actions.UI.Disable();
    }

    private void OnDestroy()
    {
        _cameraTween?.Kill();
        _actions?.Disable();
        _actions?.Dispose();
        SoundManager.StopMusic();
    }

    private void StartMenu(InputAction.CallbackContext context)
    {
        StartMenu();
    }

    public void StartMenu()
    {
        if (_started)
            return;

        _started = true;
        s_wasStartedBySubmit = true;
        HideIntroText();
        OpenDoors();
        MoveCameraToMenu();
    }

    private void HideIntroText()
    {
        if (_introText != null)
            _introText.SetActive(false);
    }

    private void OpenDoors()
    {
        if (_doorsAnimator != null)
            _doorsAnimator.SetTrigger(_openDoorsTrigger);
    }

    private void OpenDoorsImmediately()
    {
        if (_doorsAnimator == null || string.IsNullOrWhiteSpace(_openDoorsState))
            return;

        _doorsAnimator.Play(_openDoorsState, 0, 1f);
        _doorsAnimator.Update(0f);
    }

    private void MoveCameraToMenu()
    {
        if (_camera == null || _cameraTarget == null)
        {
            ShowButtons();
            return;
        }

        _cameraTween?.Kill();
        _cameraTween = _camera
            .DOMove(_cameraTarget.position, _cameraMoveDuration)
            .OnComplete(() =>
            {
                ShowButtons();
                SoundManager.PlayMusic(MenuMusicId);
            });
    }

    private void ShowMenuImmediately()
    {
        _started = true;
        HideIntroText();
        OpenDoorsImmediately();
        MoveCameraToTarget();
        ShowButtons();
        SoundManager.PlayMusic(MenuMusicId, 0f);
    }

    private void MoveCameraToTarget()
    {
        if (_camera == null || _cameraTarget == null)
            return;

        _cameraTween?.Kill();
        _camera.position = _cameraTarget.position;
        _camera.rotation = _cameraTarget.rotation;
    }

    private void ShowButtons()
    {
        _panelSwitcher?.ShowMainPanel();
    }
}
