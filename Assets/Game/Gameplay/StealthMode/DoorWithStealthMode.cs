using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorWithStealthMode : Door
{
    [SerializeField] private Transform _snapPosition;
    [SerializeField] private Transform _confirmSnapPosition;

    [SerializeField] private string _playerLayerName = "Player";

    [SerializeField, Min(0f)] private float _snapDuration = 0.35f;
    [SerializeField, Min(0f)] private float _confirmSnapDuration = 0.25f;
    [SerializeField, Min(0f)] private float _returnDuration = 0.25f;

    [SerializeField] private Ease _snapEase = Ease.OutCubic;
    [SerializeField] private Ease _confirmSnapEase = Ease.OutCubic;
    [SerializeField] private Ease _returnEase = Ease.OutCubic;
    [SerializeField, Min(0f)] private float _doorAnimationWaitTime = 0.7f;
    [SerializeField] private ColliderBehaviour _colliderBehaviour;

    private Sequence _snapSequence;
    private bool _inZone;
    private bool _inSnapMode;
    private bool _isSnapped;

    private bool _wasPlayerControllerEnabled;
    private bool _wasInteractionControllerEnabled;

    private Vector3 _returnPlayerPosition;
    private Quaternion _returnPlayerRotation;
    private Vector3 _returnCameraPosition;
    private Quaternion _returnCameraRotation;

    private Transform _player;
    private Transform _camera;

    private InputSystem_Actions _input;

    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();
        _input.Player.Enable();

        _input.Player.Interact.started += OnConfirmStarted;
        _input.Player.ExitDoor.started += OnReturnStarted;

        if (_colliderBehaviour != null)
        {
            _colliderBehaviour.OnTriggerEntered.AddListener(OnTriggerEntered);
            _colliderBehaviour.OnTriggerExited.AddListener(OnTriggerExited);
        }
    }

    private void OnDisable()
    {
        if (_input != null)
        {
            _input.Player.Interact.started -= OnConfirmStarted;
            _input.Player.ExitDoor.started -= OnReturnStarted;
            _input.Player.Disable();
        }

        if (_colliderBehaviour != null)
        {
            _colliderBehaviour.OnTriggerEntered.RemoveListener(OnTriggerEntered);
            _colliderBehaviour.OnTriggerExited.RemoveListener(OnTriggerExited);
        }

        if (_inSnapMode)
            RestoreControls();

        _inSnapMode = false;
        _isSnapped = false;

        _snapSequence?.Kill();
        _snapSequence = null;
    }

    private void OnDestroy()
    {
        _input?.Disable();
        _input?.Dispose();
        _snapSequence?.Kill();
    }

    private void OnTriggerEntered(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;

        _inZone = true;
    }

    private void OnTriggerExited(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;

        _inZone = false;
    }

    public override void Interact()
    {
        if (_inSnapMode)
            return;

        if (!StealthMode.instance.InStealthMode)
        {
            base.Interact();
            return;
        }

        if (!_inZone)
        {
            // Follow to zone hint
            return;
        }

        EnterSnapMode();
    }

    private void EnterSnapMode()
    {
        if (_snapPosition == null)
            return;

        var playerController = FirstPersonPlayerController.instance;
        var interactionController = InteractionController.instance;

        _player = PlayerGameObject.Value.transform;
        _camera = PlayerCamera.instance.Value.transform;

        SaveReturnTransform();
        SaveControlsState();

        _inSnapMode = true;
        _isSnapped = false;

        DisableControls(playerController, interactionController);

        _snapSequence?.Kill();
        _snapSequence = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .Append(_player.DOMove(_snapPosition.position, _snapDuration))
            .Join(_player.DORotateQuaternion(_snapPosition.rotation, _snapDuration))
            .Join(_camera.DORotateQuaternion(_snapPosition.rotation, _snapDuration))
            .SetEase(_snapEase)
            .OnComplete(() =>
            {
                _isSnapped = true;
            });
    }

    private void OnConfirmStarted(InputAction.CallbackContext context)
    {
        if (!_inSnapMode || !_isSnapped)
            return;

        ConfirmSnapMode();
    }

    private void ConfirmSnapMode()
    {
        _isSnapped = false;
        _snapSequence?.Kill();

        base.Interact();

        _snapSequence = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .AppendInterval(_doorAnimationWaitTime)
            .AppendCallback(SnapToConfirmPosition);
    }

    private void SnapToConfirmPosition()
    {
        if (_player == null || _camera == null)
        {
            RestoreControls();
            _inSnapMode = false;
            return;
        }

        var target = _confirmSnapPosition != null ? _confirmSnapPosition : _snapPosition;

        _snapSequence = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .Append(_player.DOMove(target.position, _confirmSnapDuration))
            .Join(_player.DORotateQuaternion(target.rotation, _confirmSnapDuration))
            .Join(_camera.DORotateQuaternion(target.rotation, _confirmSnapDuration))
            .SetEase(_confirmSnapEase)
            .OnComplete(() =>
            {
                RestoreControls();
                _inSnapMode = false;
            });
    }
    
    private void OnReturnStarted(InputAction.CallbackContext context)
    {
        if (!_inSnapMode || !_isSnapped)
            return;

        ReturnFromSnapMode();
    }

    private void ReturnFromSnapMode()
    {
        _isSnapped = false;
        _snapSequence?.Kill();

        if (_player == null || _camera == null)
        {
            RestoreControls();
            _inSnapMode = false;
            return;
        }

        _snapSequence = DOTween.Sequence()
            .SetTarget(this)
            .SetUpdate(UpdateType.Late)
            .Append(_player.DOMove(_returnPlayerPosition, _returnDuration))
            .Join(_player.DORotateQuaternion(_returnPlayerRotation, _returnDuration))
            .Join(_camera.DOMove(_returnCameraPosition, _returnDuration))
            .Join(_camera.DORotateQuaternion(_returnCameraRotation, _returnDuration))
            .SetEase(_returnEase)
            .OnComplete(() =>
            {
                RestoreControls();
                _inSnapMode = false;
            });
    }

    private void SaveReturnTransform()
    {
        _returnPlayerPosition = _player.position;
        _returnPlayerRotation = _player.rotation;
        _returnCameraPosition = _camera.position;
        _returnCameraRotation = _camera.rotation;
    }

    private void SaveControlsState()
    {
        var playerController = FirstPersonPlayerController.instance;
        var interactionController = InteractionController.instance;

        _wasPlayerControllerEnabled = playerController != null && playerController.enabled;
        _wasInteractionControllerEnabled = interactionController != null && interactionController.enabled;
    }

    private static void DisableControls(
        FirstPersonPlayerController playerController,
        InteractionController interactionController)
    {
        if (playerController != null)
            playerController.enabled = false;

        if (interactionController != null)
            interactionController.enabled = false;
    }

    private void RestoreControls()
    {
        var playerController = FirstPersonPlayerController.instance;
        var interactionController = InteractionController.instance;

        if (playerController != null)
        {
            playerController.SyncRotationWithTransform();
            playerController.enabled = _wasPlayerControllerEnabled;
        }

        if (interactionController != null)
            interactionController.enabled = _wasInteractionControllerEnabled;
    }
}
