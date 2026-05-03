using UnityEngine;

public class CoverState : PatrolState
{
    [SerializeField] private Cover[] _covers;
    [SerializeField] private float _waitTime = 15f;

    private bool _timeSet;
    private float _timeLeft;
    private bool _changeRequested;

    private Door _lastDoor;

    private Cover _cover;

    private bool _pathDoorClosed;
    private bool _coverDoorClosed;

    public override void OnStateEnter()
    {
        _doorOpener.tickOpUpdate = false;
        _agent.speed = _speed;
        _speedNameHash = Animator.StringToHash(_speedName);
        
        _cover = GetRandomCover();
        _currentPoint = _cover.Point.position;
        _agent.SetDestination(_currentPoint);
    }

    public override void OnStateTick()
    {
        if (_doorOpener.TickTryOpenDoorOnPath(out var door))
        {
            _lastDoor = door;
            _lastDoor.blocked = true;
        }

        if (_lastDoor != null && _lastDoor.ShouldCloseFor(_agent.transform) && !_pathDoorClosed)
        {
            if (_lastDoor.State != DoorState.Close)
                _lastDoor.Interact();

            _lastDoor.blocked = false;
            _lastDoor = null;
            _pathDoorClosed = true;
        }
        
        float speed = _agent.velocity.magnitude / _agent.speed;
        _animator.SetFloat(_speedNameHash, speed);

        if (_inCover)
        {
            
            
            if (!_coverDoorClosed && _cover.Door.State != DoorState.Close)
            {
                _cover.Door.Interact();
                _coverDoorClosed = true;
            }
            
            if (!_timeSet)
            {
                _timeLeft = _waitTime;
                _timeSet = true;
            }
            
            _timeLeft -= Time.deltaTime;
            
            if (_timeLeft <= 0)
                _changeRequested = true;
        }
        else
        {
            // here
        }

        if (_changeRequested)
        {
            _changeRequested = false;
            _timeSet = false;
            _timeLeft = 0;
            _pathDoorClosed = false;
            _coverDoorClosed = false;
            if (_lastDoor != null)
                _lastDoor.blocked = false;

            _lastDoor = null;
            
            _cover = GetRandomCover();
            _currentPoint = _cover.Point.position;
            
            _agent.SetDestination(_currentPoint);
        }
    }

    private Cover GetRandomCover()
    {
        var index = Random.Range(0, _covers.Length); // without determinism
        
        return _covers[index];
    }

    private bool _inCover => !_agent.pathPending && _agent.remainingDistance <= _toPointError;
}
