using UnityEngine;
using UnityEngine.AI;

public class PatrolState : FsmStateBehaviour
{
    [SerializeField] protected EnemyDoorOpener _doorOpener;
    [SerializeField] protected Transform[] _points;
    [SerializeField] protected NavMeshAgent _agent;
    [SerializeField] protected float _toPointError = 0.5f;
    [SerializeField] protected float _speed = 1.5f;
    [SerializeField] protected string _speedName = "speed";
    [SerializeField] protected Animator _animator;
    
    protected int _speedNameHash;
    protected Vector3 _currentPoint;
    
    public override void OnStateEnter()
    {
        _doorOpener.tickOpUpdate = false;
        _agent.speed = _speed;
        _speedNameHash = Animator.StringToHash(_speedName);
        
        _currentPoint = GetRandomPoint();
        _agent.SetDestination(_currentPoint);
    }

    public override void OnStateTick()
    {
        _doorOpener.TickTryOpenDoorOnPath(out _);
        float speed = _agent.velocity.magnitude / _agent.speed;
        _animator.SetFloat(_speedNameHash, speed);
        
        if (!_agent.pathPending && _agent.remainingDistance <= _toPointError)
        {
            _currentPoint = GetRandomPoint();
            _agent.SetDestination(_currentPoint);
        }
    }

    public override void OnStateExit()
    {
        _agent.ResetPath();
    }

    protected virtual Vector3 GetRandomPoint()
    {
        var index = Random.Range(0, _points.Length); // without determinism
        
        return _points[index].position;
    }
}
