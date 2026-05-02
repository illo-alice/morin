using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class EnergyManipulatorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform _cameraTarget;
    [SerializeField, Min(0f)] private float _enterDuration = 0.35f;
    [SerializeField, Min(0f)] private float _exitDuration = 0.25f;
    [SerializeField] private Ease _enterEase = Ease.OutCubic;
    [SerializeField] private Ease _exitEase = Ease.OutCubic;
    [SerializeField] private bool _snapInsteadOfTween;
    [SerializeField] private bool _blockPlayerInput = true;
    [SerializeField] private bool _autoFindCanvases = true;
    [SerializeField] private Canvas[] _canvases;

    private InputSystem_Actions _inputActions;
    private Tween _cameraTween;
    private Transform _cameraTransform;
    private FirstPersonPlayerController _playerController;
    private readonly List<CanvasCameraState> _canvasCameraStates = new();
    private Transform _returnParent;
    private int _returnSiblingIndex;
    private Vector3 _returnWorldPosition;
    private Quaternion _returnWorldRotation;
    private Vector3 _returnLocalPosition;
    private Quaternion _returnLocalRotation;
    private Vector3 _returnLocalScale;
    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;
    private bool _blockedPlayerInput;
    private bool _isActive;

    private void Awake()
    {
        ResolveReferences();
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
        {
            _inputActions.UI.Cancel.performed -= OnCancelPerformed;
            _inputActions.UI.Disable();
        }

        ExitImmediate();
    }

    private void OnDestroy()
    {
        _cameraTween?.Kill();
        _inputActions?.Dispose();
        _inputActions = null;
    }

    public void Interact()
    {
        if (_isActive)
        {
            Exit();
            return;
        }

        TryEnter();
    }

    public bool TryEnter()
    {
        if (_isActive)
            return true;

        if (!PlayerActivityManager.Instance.TryActivate(PlayerActivityKind.Manipulator, this))
            return false;

        ResolveReferences();

        if (_cameraTarget == null || _cameraTransform == null)
        {
            PlayerActivityManager.Current?.Deactivate(this);
            Debug.LogWarning($"{nameof(EnergyManipulatorInteractable)} needs camera target and player camera references.", this);
            return false;
        }

        _isActive = true;
        _returnParent = _cameraTransform.parent;
        _returnSiblingIndex = _cameraTransform.GetSiblingIndex();
        _returnWorldPosition = _cameraTransform.position;
        _returnWorldRotation = _cameraTransform.rotation;
        _returnLocalPosition = _cameraTransform.localPosition;
        _returnLocalRotation = _cameraTransform.localRotation;
        _returnLocalScale = _cameraTransform.localScale;

        _playerController?.BeginCameraExternalOverride();
        ApplyCanvasEventCamera();
        EventSystem.current?.SetSelectedGameObject(null);

        if (_blockPlayerInput)
            BlockPlayerInput();

        MoveCameraToTarget();
        return true;
    }

    public void Exit()
    {
        if (!_isActive)
            return;

        MoveCameraBack(_exitDuration, _exitEase)
            .OnComplete(() =>
            {
                RestoreCameraTransform();
                FinishExit();
            });
    }

    private void ExitImmediate()
    {
        if (!_isActive)
            return;

        _cameraTween?.Kill();

        if (_cameraTransform != null)
            RestoreCameraTransform();

        FinishExit();
    }

    private void FinishExit()
    {
        if (!_isActive)
            return;

        _isActive = false;
        RestoreCanvasEventCameras();
        EventSystem.current?.SetSelectedGameObject(null);
        UnblockPlayerInput();
        _playerController?.EndCameraExternalOverride();
        PlayerActivityManager.Current?.Deactivate(this);
    }

    private void MoveCameraToTarget()
    {
        _cameraTween?.Kill();

        if (_snapInsteadOfTween || _enterDuration <= 0f)
        {
            AttachCameraToTarget();
            _cameraTween = DOVirtual.DelayedCall(0f, () => { });
            return;
        }

        _cameraTween = DOTween.Sequence()
            .Append(_cameraTransform.DOMove(_cameraTarget.position, _enterDuration))
            .Join(_cameraTransform.DORotateQuaternion(_cameraTarget.rotation, _enterDuration))
            .SetEase(_enterEase)
            .OnComplete(AttachCameraToTarget)
            .SetUpdate(UpdateType.Late)
            .SetTarget(this);
    }

    private void AttachCameraToTarget()
    {
        if (!_isActive || _cameraTransform == null || _cameraTarget == null)
            return;

        _cameraTransform.SetParent(_cameraTarget, false);
        _cameraTransform.localPosition = Vector3.zero;
        _cameraTransform.localRotation = Quaternion.identity;
        _cameraTransform.localScale = Vector3.one;
    }

    private Tween MoveCameraBack(float duration, Ease ease)
    {
        _cameraTween?.Kill();

        if (_cameraTransform == null)
            return DOVirtual.DelayedCall(0f, () => { });

        _cameraTransform.SetParent(_returnParent, true);

        if (_snapInsteadOfTween || duration <= 0f)
        {
            RestoreCameraTransform();
            return DOVirtual.DelayedCall(0f, () => { });
        }

        _cameraTween = DOTween.Sequence()
            .Append(_cameraTransform.DOMove(_returnWorldPosition, duration))
            .Join(_cameraTransform.DORotateQuaternion(_returnWorldRotation, duration))
            .SetEase(ease)
            .SetUpdate(UpdateType.Late)
            .SetTarget(this);

        return _cameraTween;
    }

    private void RestoreCameraTransform()
    {
        if (_cameraTransform == null)
            return;

        _cameraTransform.SetParent(_returnParent, false);
        _cameraTransform.localPosition = _returnLocalPosition;
        _cameraTransform.localRotation = _returnLocalRotation;
        _cameraTransform.localScale = _returnLocalScale;

        if (_returnParent != null)
        {
            var clampedIndex = Mathf.Clamp(_returnSiblingIndex, 0, _returnParent.childCount - 1);
            _cameraTransform.SetSiblingIndex(clampedIndex);
        }
    }

    private void OnCancelPerformed(InputAction.CallbackContext context)
    {
        if (_isActive)
            Exit();
    }

    private void ResolveReferences()
    {
        var camera = ResolvePlayerCamera();

        if (camera != null)
            _cameraTransform = camera.transform;

        if (_playerController == null)
            _playerController = FindFirstObjectByType<FirstPersonPlayerController>();

        if (_autoFindCanvases && (_canvases == null || _canvases.Length == 0))
            _canvases = GetComponentsInChildren<Canvas>(true);
    }

    private void ApplyCanvasEventCamera()
    {
        _canvasCameraStates.Clear();

        var camera = _cameraTransform != null ? _cameraTransform.GetComponent<Camera>() : null;

        if (camera == null)
            camera = ResolvePlayerCamera();

        if (camera == null)
            return;

        var canvases = GetCanvases();

        for (var i = 0; i < canvases.Length; i++)
        {
            var canvas = canvases[i];

            if (canvas == null || canvas.renderMode != RenderMode.WorldSpace)
                continue;

            _canvasCameraStates.Add(new CanvasCameraState(canvas, canvas.worldCamera));
            canvas.worldCamera = camera;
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

    private static Camera ResolvePlayerCamera()
    {
        var playerCamera = PlayerCamera.instance;

        if (playerCamera != null && playerCamera.Value != null)
            return playerCamera.Value;

        return Camera.main;
    }

    private void RestoreCanvasEventCameras()
    {
        for (var i = 0; i < _canvasCameraStates.Count; i++)
        {
            var state = _canvasCameraStates[i];

            if (state.Canvas != null)
                state.Canvas.worldCamera = state.WorldCamera;
        }

        _canvasCameraStates.Clear();
    }

    private void BlockPlayerInput()
    {
        if (_blockedPlayerInput)
            return;

        _blockedPlayerInput = true;

        if (_playerController != null)
        {
            _playerController.BlockMovement();
            _playerController.BlockCameraLook();
            _playerController.ReleaseCursor();
            return;
        }

        _previousCursorLockMode = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UnblockPlayerInput()
    {
        if (!_blockedPlayerInput)
            return;

        _blockedPlayerInput = false;

        if (_playerController != null)
        {
            _playerController.UnblockMovement();
            _playerController.UnblockCameraLook();
            _playerController.LockCursorBySettings();
            return;
        }

        Cursor.lockState = _previousCursorLockMode;
        Cursor.visible = _previousCursorVisible;
    }

    private readonly struct CanvasCameraState
    {
        public CanvasCameraState(Canvas canvas, Camera worldCamera)
        {
            Canvas = canvas;
            WorldCamera = worldCamera;
        }

        public Canvas Canvas { get; }
        public Camera WorldCamera { get; }
    }
}
