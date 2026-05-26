using UnityEngine;
using DG.Tweening;
using UnityEngine.InputSystem;
using UnityEngine.Animations.Rigging;

public class BackpackOpenClose : MonoBehaviour
{
    [SerializeField] private Transform _targetForRightHandInside;
    [SerializeField] private Transform _targetForLeftHandInside;
    
    [SerializeField] private Transform _targetForRightHand;
    [SerializeField] private Transform _targetForLeftHand;
    
    [SerializeField] private Transform _backPack;
    [SerializeField] private Transform _defaultBackPackRoot;
    [SerializeField] private Transform _animationRoot;
    [SerializeField] private Transform _start;
    [SerializeField] private Transform _end;
    [SerializeField] private float _startToEndTime;
    [SerializeField] private TwoBoneIKConstraint _rightHandIk;
    [SerializeField] private TwoBoneIKConstraint _leftHandIk;
    [SerializeField] private FirstPersonPlayerController _playerController;
    
    private BackpackToggleState _state = BackpackToggleState.Closed;
    private InputSystem_Actions _input;
    private Sequence _sequence;
    private bool _hasActiveActivity;

    private Vector3 _closedLocalPosition;
    private Quaternion _closedLocalRotation;
    private Vector3 _closedLocalScale;

    private void Awake()
    {
        if (_playerController == null)
            _playerController = GetComponent<FirstPersonPlayerController>();

        _closedLocalPosition = _backPack.localPosition;
        _closedLocalRotation = _backPack.localRotation;
        _closedLocalScale = _backPack.localScale;
    }
    
    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();

        _input.Player.ToggleBackpack.started -= Toggle;
        _input.Player.ToggleBackpack.started += Toggle;

        _input.Player.Enable();
    }

    private void OnDisable()
    {
        if (_input == null)
            return;

        _input.Player.ToggleBackpack.started -= Toggle;
        _input.Player.Disable();
        _sequence?.Kill();
        if (_hasActiveActivity)
            UnblockPlayerControl();
        ReleaseActivity();
    }
    
    private void OnDestroy()
    {
        if (_input == null)
            return;

        _input.Disable();
        _input.Dispose();
        _input = null;
    }

    private void Toggle(InputAction.CallbackContext context) => Toggle();
    
    public void Toggle()
    {
        if (_state == BackpackToggleState.Opened)
            Close();
        else if (_state == BackpackToggleState.Closed)
            TryOpen();
    }

    public bool TryOpen()
    {
        if (_state != BackpackToggleState.Closed) return false;
        if (!PlayerActivityManager.Instance.TryActivate(PlayerActivityKind.Backpack, this)) return false;

        Open();
        
        return true;
    }

    public bool TryClose()
    {
        if (_state != BackpackToggleState.Opened) return false;
        
        Close();
        
        return true;
    }

    private void Open()
    {
        _sequence?.Kill();
        _hasActiveActivity = true;
        _state = BackpackToggleState.InProcess;
        _playerController?.BlockMovement();
        _playerController?.BlockCameraLook();
        _playerController?.ReleaseCursor();
        
        _backPack.SetParent(_animationRoot, true);

        _backPack.localPosition = _start.localPosition;
        _backPack.localRotation = _start.localRotation;
        SetHandIkWeight(0f);
        
        _sequence = DOTween.Sequence();
        
        _sequence.Append(_backPack.DOLocalMove(_end.localPosition, _startToEndTime)
            .SetEase(Ease.OutCubic));
        
        _sequence.Join(_backPack.DOLocalRotateQuaternion(_end.localRotation, _startToEndTime)
            .SetEase(Ease.OutCubic));

        _sequence.Join(DOTween.To(GetHandIkWeight, SetHandIkWeight, 1f, _startToEndTime)
            .SetEase(Ease.OutCubic));

        _sequence.OnUpdate(SyncHandTargets);

        _sequence.AppendCallback(() =>
        {
            SyncHandTargets();
            _state = BackpackToggleState.Opened;
        });
    }

    private void Close()
    {
        _sequence?.Kill();
        _state = BackpackToggleState.InProcess;
        
        _backPack.SetParent(_animationRoot, false);

        _sequence = DOTween.Sequence();
        
        _sequence.Append(_backPack.DOLocalMove(_start.localPosition, _startToEndTime)
            .SetEase(Ease.OutCubic));
        
        _sequence.Join(_backPack.DOLocalRotateQuaternion(_start.localRotation, _startToEndTime)
            .SetEase(Ease.OutCubic));

        _sequence.Join(DOTween.To(GetHandIkWeight, SetHandIkWeight, 0f, _startToEndTime)
            .SetEase(Ease.OutCubic));

        _sequence.OnUpdate(SyncHandTargets);

        _sequence.AppendCallback(() =>
        {
            SyncHandTargets();
            _backPack.SetParent(_defaultBackPackRoot, false);
            _backPack.localPosition = _closedLocalPosition;
            _backPack.localRotation = _closedLocalRotation;
            _backPack.localScale = _closedLocalScale;
            SetHandIkWeight(0f);
            UnblockPlayerControl();
            ReleaseActivity();
        
            _state = BackpackToggleState.Closed;
        });
    }

    private void SyncHandTargets()
    {
        if (_targetForRightHandInside != null && _targetForRightHand != null)
        {
            _targetForRightHand.position = _targetForRightHandInside.position;
            _targetForRightHand.rotation = _targetForRightHandInside.rotation;
        }

        if (_targetForLeftHandInside != null && _targetForLeftHand != null)
        {
            _targetForLeftHand.position = _targetForLeftHandInside.position;
            _targetForLeftHand.rotation = _targetForLeftHandInside.rotation;
        }
    }

    private float GetHandIkWeight()
    {
        if (_rightHandIk != null)
            return _rightHandIk.weight;

        if (_leftHandIk != null)
            return _leftHandIk.weight;

        return 0f;
    }

    private void SetHandIkWeight(float weight)
    {
        if (_rightHandIk != null)
            _rightHandIk.weight = weight;

        if (_leftHandIk != null)
            _leftHandIk.weight = weight;
    }

    private void ReleaseActivity()
    {
        if (!_hasActiveActivity)
            return;

        _hasActiveActivity = false;
        PlayerActivityManager.Current?.Deactivate(this);
    }

    private void UnblockPlayerControl()
    {
        _playerController?.UnblockMovement();
        _playerController?.UnblockCameraLook();
        _playerController?.LockCursorBySettings();
    }
}

public enum BackpackToggleState
{
    Opened,
    Closed,
    InProcess,
}
