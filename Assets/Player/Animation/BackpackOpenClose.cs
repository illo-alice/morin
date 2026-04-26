using UnityEngine;
using DG.Tweening;
using UnityEngine.InputSystem;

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
    
    private BackpackToggleState _state = BackpackToggleState.Closed;
    private InputSystem_Actions _input;
    private Sequence _sequence;

    private Vector3 _closedLocalPosition;
    private Quaternion _closedLocalRotation;
    private Vector3 _closedLocalScale;

    private void Awake()
    {
        _closedLocalPosition = _backPack.localPosition;
        _closedLocalRotation = _backPack.localRotation;
        _closedLocalScale = _backPack.localScale;
    }
    
    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();

        _input.Player.ToggleBackpack.started -= Toggle;
        _input.Player.ToggleBackpack.started += Toggle;

        _input.Enable();
    }

    private void OnDisable()
    {
        if (_input == null)
            return;

        _input.Player.ToggleBackpack.started -= Toggle;
        _input.Disable();
        _sequence?.Kill();
    }
    
    private void OnDestroy()
    {
        if (_input == null)
            return;

        _input.Dispose();
        _input = null;
    }

    private void Toggle(InputAction.CallbackContext context) => Toggle();
    
    public void Toggle()
    {
        if (_state == BackpackToggleState.Opened)
            Close();
        else if (_state == BackpackToggleState.Closed)
            Open();
    }

    public bool TryOpen()
    {
        if (_state != BackpackToggleState.Closed) return false;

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
        _state = BackpackToggleState.InProcess;
        
        _backPack.SetParent(_animationRoot, true);

        _backPack.localPosition = _start.localPosition;
        _backPack.localRotation = _start.localRotation;
        
        _sequence = DOTween.Sequence();
        
        _sequence.Append(_backPack.DOLocalMove(_end.localPosition, _startToEndTime)
            .SetEase(Ease.OutCubic));
        
        _sequence.Join(_backPack.DOLocalRotateQuaternion(_end.localRotation, _startToEndTime)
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

        _sequence.OnUpdate(SyncHandTargets);

        _sequence.AppendCallback(() =>
        {
            SyncHandTargets();
            _backPack.SetParent(_defaultBackPackRoot, false);
            _backPack.localPosition = _closedLocalPosition;
            _backPack.localRotation = _closedLocalRotation;
            _backPack.localScale = _closedLocalScale;
        
            _state = BackpackToggleState.Closed;
        });
    }

    private void SyncHandTargets()
    {
        if (_targetForRightHandInside != null && _targetForRightHand != null)
            _targetForRightHand.position = _targetForRightHandInside.position;

        if (_targetForLeftHandInside != null && _targetForLeftHand != null)
            _targetForLeftHand.position = _targetForLeftHandInside.position;
    }
}

public enum BackpackToggleState
{
    Opened,
    Closed,
    InProcess,
}
