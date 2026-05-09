using UnityEngine;

public class SpiritFlyState : FsmStateBehaviour
{
    [SerializeField] private Transform actor;
    [SerializeField] private Transform flightCenter;
    [SerializeField, Min(0.1f)] private float flightRadius = 4f;
    [SerializeField, Min(0f)] private float verticalRange = 1.5f;
    [SerializeField, Min(0.01f)] private float moveSpeed = 2f;
    [SerializeField, Min(0.01f)] private float turnSpeed = 6f;
    [SerializeField, Min(0f)] private float targetReachDistance = 0.35f;
    [SerializeField, Min(0f)] private float hoverAmplitude = 0.18f;
    [SerializeField, Min(0f)] private float hoverFrequency = 2.2f;
    [SerializeField] private LayerMask obstacleMask = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.01f)] private float bodyRadius = 0.35f;
    [SerializeField, Min(0f)] private float wallPadding = 0.2f;
    [SerializeField, Min(1)] private int targetPickAttempts = 12;

    private Vector3 _homePosition;
    private Vector3 _targetPosition;
    private float _hoverSeed;

    public override void OnStateEnter()
    {
        var targetActor = GetActor();

        if (targetActor == null)
            return;

        _homePosition = flightCenter != null ? flightCenter.position : targetActor.position;
        _hoverSeed = Random.value * 100f;
        PickNextTarget();
    }

    public override void OnStateTick()
    {
        var targetActor = GetActor();

        if (targetActor == null)
            return;

        var currentPosition = targetActor.position;
        var toTarget = _targetPosition - currentPosition;

        if (toTarget.sqrMagnitude <= targetReachDistance * targetReachDistance)
        {
            PickNextTarget();
            toTarget = _targetPosition - currentPosition;
        }

        if (toTarget.sqrMagnitude > 0.0001f)
        {
            var direction = toTarget.normalized;

            if (Physics.SphereCast(currentPosition, bodyRadius, direction, out var hit, bodyRadius + wallPadding, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                PickNextTarget();
                return;
            }

            var move = direction * (moveSpeed * Time.deltaTime);

            if (move.sqrMagnitude > toTarget.sqrMagnitude)
                move = toTarget;

            targetActor.position = currentPosition + move + GetHoverOffset();

            var targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            targetActor.rotation = Quaternion.Slerp(targetActor.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    private void PickNextTarget()
    {
        var targetActor = GetActor();
        var fromPosition = targetActor != null ? targetActor.position : _homePosition;
        var attempts = Mathf.Max(1, targetPickAttempts);

        for (var i = 0; i < attempts; i++)
        {
            var candidate = GetRandomFlightPoint();

            if (IsPointClear(candidate) && HasClearPath(fromPosition, candidate))
            {
                _targetPosition = candidate;
                return;
            }
        }

        _targetPosition = _homePosition;
    }

    private Vector3 GetRandomFlightPoint()
    {
        var randomPoint = Random.insideUnitSphere * flightRadius;
        randomPoint.y = Random.Range(-verticalRange, verticalRange);
        return _homePosition + randomPoint;
    }

    private bool IsPointClear(Vector3 position)
    {
        return !Physics.CheckSphere(position, bodyRadius + wallPadding, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private bool HasClearPath(Vector3 from, Vector3 to)
    {
        var delta = to - from;
        var distance = delta.magnitude;

        if (distance <= 0.001f)
            return true;

        return !Physics.SphereCast(from, bodyRadius, delta / distance, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private Vector3 GetHoverOffset()
    {
        if (hoverAmplitude <= 0f || hoverFrequency <= 0f)
            return Vector3.zero;

        var offset = Mathf.Sin((Time.time + _hoverSeed) * hoverFrequency) * hoverAmplitude;
        return Vector3.up * (offset * Time.deltaTime);
    }

    private Transform GetActor()
    {
        if (actor != null)
            return actor;

        return Machine != null ? Machine.transform : transform;
    }
}
