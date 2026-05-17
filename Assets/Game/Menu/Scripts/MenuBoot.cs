using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class MenuBoot : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private bool _startOnSubmit = true;

    [Header("Intro")]
    [SerializeField] private GameObject _introText;
    [SerializeField] private Animator _doorsAnimator;
    [SerializeField] private string _openDoorsTrigger = "open";

    [Header("Camera")]
    [SerializeField] private Transform _camera;
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private float _cameraMoveDuration = 3f;

    [Header("Panels")]
    [SerializeField] private MenuPanelSwitcher _panelSwitcher;

    private InputSystem_Actions _actions;
    private Tween _cameraTween;
    private bool _started;

    private void Awake()
    {
        _actions = new InputSystem_Actions();

        if (_panelSwitcher == null)
            _panelSwitcher = FindFirstObjectByType<MenuPanelSwitcher>();
    }

    private void OnEnable()
    {
        _actions.Enable();

        if (_startOnSubmit)
            _actions.UI.Submit.started += StartMenu;
    }

    private void OnDisable()
    {
        if (_actions == null)
            return;

        if (_startOnSubmit)
            _actions.UI.Submit.started -= StartMenu;

        _actions.Disable();
    }

    private void OnDestroy()
    {
        _cameraTween?.Kill();
        _actions?.Dispose();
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
            .OnComplete(ShowButtons);
    }

    private void ShowButtons()
    {
        _panelSwitcher?.ShowMainPanel();
    }
}
