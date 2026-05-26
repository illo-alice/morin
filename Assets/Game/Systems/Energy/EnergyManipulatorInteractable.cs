using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class EnergyManipulatorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform _cameraTarget;
    [SerializeField, Min(0f)] private float _enterDuration = 0.35f;
    [SerializeField, Min(0f)] private float _exitDuration = 0.25f;
    [SerializeField] private Ease _enterEase = Ease.OutCubic;
    [SerializeField] private Ease _exitEase = Ease.OutCubic;
    [SerializeField] private bool _snapInsteadOfTween;
    [SerializeField] private bool _autoFindCanvases = true;
    [SerializeField] private Canvas[] _canvases;

    private readonly List<CanvasState> _canvasStates = new();

    private InputSystem_Actions _inputActions;
    private Tween _cameraTween;
    private Camera _camera;
    private Transform _cameraTransform;
    private FirstPersonPlayerController _playerController;

    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;
    private bool _wasPlayerControllerEnabled;

    private bool _isOpen;
    private bool _isClosing;
    private bool _hasActiveActivity;
    private bool _hasCameraReturnPose;

    private Vector3 _returnCameraPosition;
    private Quaternion _returnCameraRotation;

    private void Awake()
    {
        ResolveReferences();
        SetCanvasesVisible(false);
    }

    private void OnEnable()
    {
        _inputActions ??= new InputSystem_Actions();

        _inputActions.UI.Cancel.performed -= OnCancelPerformed;
        _inputActions.UI.Cancel.performed += OnCancelPerformed;
        _inputActions.UI.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
            _inputActions.UI.Cancel.performed -= OnCancelPerformed;

        CloseImmediate();
    }

    private void OnDestroy()
    {
        _cameraTween?.Kill();

        if (_inputActions != null)
        {
            _inputActions.UI.Cancel.performed -= OnCancelPerformed;
            _inputActions.Disable();
            _inputActions.Dispose();
            _inputActions = null;
        }
    }

    public void Interact()
    {
        if (_isOpen)
            Close();
        else
            TryOpen();
    }

    public bool TryOpen()
    {
        if (_isOpen)
            return true;

        if (_isClosing)
            return false;

        if (!PlayerActivityManager.Instance.TryActivate(PlayerActivityKind.Manipulator, this))
            return false;

        ResolveReferences();

        if (_cameraTransform == null || _cameraTarget == null)
        {
            PlayerActivityManager.Current?.Deactivate(this);
            return false;
        }

        _isOpen = true;
        _isClosing = false;
        _hasActiveActivity = true;

        CacheCameraReturnPose();
        DisablePlayerController();

        CacheCanvasStates();
        ApplyCanvasEventCamera();
        SetCanvasesVisible(true);

        EventSystem.current?.SetSelectedGameObject(null);

        MoveCameraToTarget();

        return true;
    }

    public void Close()
    {
        if (!_isOpen || _isClosing)
            return;

        _isClosing = true;

        MoveCameraBack().OnComplete(FinishClose);
    }

    private void CloseImmediate()
    {
        if (!_isOpen && !_hasActiveActivity)
            return;

        _cameraTween?.Kill();
        RestoreCameraTransform();
        FinishClose();
    }

    private void FinishClose()
    {
        if (!_isOpen && !_hasActiveActivity)
            return;

        _cameraTween?.Kill();

        RestoreCameraTransform();

        _isOpen = false;
        _isClosing = false;

        RestoreCanvasStates();
        EventSystem.current?.SetSelectedGameObject(null);

        RestorePlayerController();

        _hasCameraReturnPose = false;
        ReleaseActivity();
    }

    private void DisablePlayerController()
    {
        _previousCursorLockMode = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (_playerController == null)
            return;

        _wasPlayerControllerEnabled = _playerController.enabled;
        _playerController.enabled = false;
    }

    private void RestorePlayerController()
    {
        if (_playerController != null)
            _playerController.enabled = _wasPlayerControllerEnabled;

        Cursor.lockState = _previousCursorLockMode;
        Cursor.visible = _previousCursorVisible;
    }

    private void CacheCameraReturnPose()
    {
        _returnCameraPosition = _cameraTransform.position;
        _returnCameraRotation = _cameraTransform.rotation;
        _hasCameraReturnPose = true;
    }

    private void MoveCameraToTarget()
    {
        _cameraTween?.Kill();

        if (_cameraTransform == null || _cameraTarget == null)
            return;

        if (_snapInsteadOfTween || _enterDuration <= 0f)
        {
            _cameraTransform.SetPositionAndRotation(_cameraTarget.position, _cameraTarget.rotation);
            return;
        }

        _cameraTween = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .Append(_cameraTransform.DOMove(_cameraTarget.position, _enterDuration))
            .Join(_cameraTransform.DORotateQuaternion(_cameraTarget.rotation, _enterDuration))
            .SetEase(_enterEase);
    }

    private Tween MoveCameraBack()
    {
        _cameraTween?.Kill();

        if (_cameraTransform == null || !_hasCameraReturnPose)
            return DOVirtual.DelayedCall(0f, () => { });

        if (_snapInsteadOfTween || _exitDuration <= 0f)
        {
            RestoreCameraTransform();
            return DOVirtual.DelayedCall(0f, () => { });
        }

        _cameraTween = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .Append(_cameraTransform.DOMove(_returnCameraPosition, _exitDuration))
            .Join(_cameraTransform.DORotateQuaternion(_returnCameraRotation, _exitDuration))
            .SetEase(_exitEase);

        return _cameraTween;
    }

    private void RestoreCameraTransform()
    {
        if (_cameraTransform == null || !_hasCameraReturnPose)
            return;

        _cameraTransform.SetPositionAndRotation(_returnCameraPosition, _returnCameraRotation);
    }

    private void ResolveReferences()
    {
        _camera = ResolvePlayerCamera();
        _cameraTransform = _camera != null ? _camera.transform : null;

        if (_playerController == null)
            _playerController = FindFirstObjectByType<FirstPersonPlayerController>();

        if (_autoFindCanvases && (_canvases == null || _canvases.Length == 0))
            _canvases = GetComponentsInChildren<Canvas>(true);
    }

    private void CacheCanvasStates()
    {
        _canvasStates.Clear();

        var canvases = GetCanvases();

        for (var i = 0; i < canvases.Length; i++)
        {
            var canvas = canvases[i];

            if (canvas == null)
                continue;

            _canvasStates.Add(new CanvasState(canvas, canvas.gameObject.activeSelf, canvas.worldCamera));
        }
    }

    private void ApplyCanvasEventCamera()
    {
        if (_camera == null)
            return;

        var canvases = GetCanvases();

        for (var i = 0; i < canvases.Length; i++)
        {
            var canvas = canvases[i];

            if (canvas == null || canvas.renderMode != RenderMode.WorldSpace)
                continue;

            canvas.worldCamera = _camera;

            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
                raycaster.ignoreReversedGraphics = false;
        }
    }

    private Canvas[] GetCanvases()
    {
        if (_canvases != null && _canvases.Length > 0)
            return _canvases;

        if (!_autoFindCanvases)
            return System.Array.Empty<Canvas>();

        _canvases = GetComponentsInChildren<Canvas>(true);
        return _canvases;
    }

    private void SetCanvasesVisible(bool visible)
    {
        var canvases = GetCanvases();

        for (var i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null)
                canvases[i].gameObject.SetActive(visible);
        }
    }

    private void RestoreCanvasStates()
    {
        for (var i = 0; i < _canvasStates.Count; i++)
        {
            var state = _canvasStates[i];

            if (state.Canvas == null)
                continue;

            state.Canvas.worldCamera = state.WorldCamera;
            state.Canvas.gameObject.SetActive(state.WasActive);
        }

        _canvasStates.Clear();
    }

    private void ReleaseActivity()
    {
        if (!_hasActiveActivity)
            return;

        _hasActiveActivity = false;
        PlayerActivityManager.Current?.Deactivate(this);
    }

    private void OnCancelPerformed(InputAction.CallbackContext context)
    {
        if (_isOpen)
            Close();
    }

    private static Camera ResolvePlayerCamera()
    {
        var playerCamera = PlayerCamera.instance;

        if (playerCamera != null && playerCamera.Value != null)
            return playerCamera.Value;

        return Camera.main;
    }

    private readonly struct CanvasState
    {
        public CanvasState(Canvas canvas, bool wasActive, Camera worldCamera)
        {
            Canvas = canvas;
            WasActive = wasActive;
            WorldCamera = worldCamera;
        }

        public Canvas Canvas { get; }
        public bool WasActive { get; }
        public Camera WorldCamera { get; }
    }
}
