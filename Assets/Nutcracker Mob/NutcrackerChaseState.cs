using UnityEngine;
using UnityEngine.AI;

public class NutcrackerChaseState : FsmStateBehaviour
{
    [SerializeField] private EnemyDoorOpener _doorOpener;
    [SerializeField] private FsmVisionSensor _visionSensor;
    [SerializeField] private NutcrackerAttackZone _attackZone;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField, Min(0f)] private float _speed = 3.2f;
    [SerializeField, Min(0f)] private float _stoppingDistance = 1.15f;
    [SerializeField, Min(0f)] private float _repathInterval = 0.15f;
    [SerializeField, Min(0f)] private float _turnSpeed = 540f;
    [SerializeField] private string _speedName = "speed";
    [SerializeField] private Animator _animator;

    private int _speedNameHash;
    private float _nextRepathTime;
    private float _defaultStoppingDistance;

    public override void OnStateEnter()
    {
        _doorOpener.tickOpUpdate = false;
        _agent.speed = _speed;
        _defaultStoppingDistance = _agent.stoppingDistance;
        _agent.stoppingDistance = _stoppingDistance;
        _agent.isStopped = false;
        _speedNameHash = Animator.StringToHash(_speedName);
        _nextRepathTime = 0f;
    }

    public override void OnStateTick()
    {
        _agent.stoppingDistance = _stoppingDistance;

        if (ShouldStopForTarget())
        {
            StopNearTarget();
            TickSpeed();
            return;
        }

        _doorOpener.TickTryOpenDoorOnPath(out _);
        _agent.isStopped = false;

        if (Time.time >= _nextRepathTime)
        {
            _nextRepathTime = Time.time + _repathInterval;
            _agent.SetDestination(GetTargetPosition());
        }

        TickSpeed();
    }

    public override void OnStateExit()
    {
        _agent.isStopped = false;
        _agent.stoppingDistance = _defaultStoppingDistance;
        _agent.ResetPath();
    }

    private Vector3 GetTargetPosition()
    {
        return _visionSensor.CurrentTarget != null
            ? _visionSensor.CurrentTarget.position
            : _visionSensor.LastSeenPosition;
    }

    private bool ShouldStopForTarget()
    {
        var target = GetTargetTransform();
        if (target == null)
            return false;

        var delta = target.position - _agent.transform.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= _stoppingDistance * _stoppingDistance;
    }

    private void StopNearTarget()
    {
        _agent.isStopped = true;
        _agent.ResetPath();

        var target = GetTargetTransform();
        if (target == null)
            return;

        var direction = target.position - _agent.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        var targetRotation = Quaternion.LookRotation(direction);
        _agent.transform.rotation = Quaternion.RotateTowards(
            _agent.transform.rotation,
            targetRotation,
            _turnSpeed * Time.deltaTime
        );
    }

    private Transform GetTargetTransform()
    {
        if (_attackZone.HasTarget)
            return _attackZone.TargetTransform;

        return _visionSensor.CurrentTarget;
    }

    private void TickSpeed()
    {
        var speed = _agent.speed > 0f ? _agent.velocity.magnitude / _agent.speed : 0f;
        _animator.SetFloat(_speedNameHash, speed * 2f);
    }
}
