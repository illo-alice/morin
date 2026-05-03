using UnityEngine;

public class FsmDebugPatrolState : FsmStateBehaviour
{
    [SerializeField] private Transform actor;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField, Min(0.01f)] private float moveSpeed = 2.5f;
    [SerializeField, Min(0f)] private float stoppingDistance = 0.15f;
    [SerializeField, Min(0f)] private float rotateSpeed = 10f;
    [SerializeField] private bool resetToFirstPointOnEnter;
    [SerializeField] private bool logStateChanges;

    private int _currentPointIndex;

    public override void OnStateEnter()
    {
        if (resetToFirstPointOnEnter)
            _currentPointIndex = 0;
        else
            _currentPointIndex = FindClosestPointIndex();

        if (logStateChanges)
            Debug.Log($"[{name}] Enter Patrol", this);
    }

    public override void OnStateTick()
    {
        var targetActor = GetActor();
        if (targetActor == null || patrolPoints == null || patrolPoints.Length == 0)
            return;

        var targetPoint = patrolPoints[_currentPointIndex];
        if (targetPoint == null)
        {
            AdvancePoint();
            return;
        }

        Vector3 targetPosition = targetPoint.position;
        Vector3 currentPosition = targetActor.position;
        Vector3 flatDelta = targetPosition - currentPosition;
        flatDelta.y = 0f;

        if (flatDelta.sqrMagnitude <= stoppingDistance * stoppingDistance)
        {
            AdvancePoint();
            return;
        }

        Vector3 move = flatDelta.normalized * moveSpeed * Time.deltaTime;
        if (move.sqrMagnitude > flatDelta.sqrMagnitude)
            move = flatDelta;

        targetActor.position += move;

        if (flatDelta.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(flatDelta.normalized, Vector3.up);
            targetActor.rotation = Quaternion.Slerp(targetActor.rotation, targetRotation, rotateSpeed * Time.deltaTime);
        }
    }

    public override void OnStateExit()
    {
        if (logStateChanges)
            Debug.Log($"[{name}] Exit Patrol", this);
    }

    private void AdvancePoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        _currentPointIndex++;
        if (_currentPointIndex >= patrolPoints.Length)
            _currentPointIndex = 0;
    }

    private int FindClosestPointIndex()
    {
        var targetActor = GetActor();
        if (targetActor == null || patrolPoints == null || patrolPoints.Length == 0)
            return 0;

        int bestIndex = 0;
        float bestDistanceSq = float.MaxValue;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            var point = patrolPoints[i];
            if (point == null)
                continue;

            float distanceSq = (point.position - targetActor.position).sqrMagnitude;
            if (distanceSq < bestDistanceSq)
            {
                bestDistanceSq = distanceSq;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private Transform GetActor()
    {
        if (actor != null)
            return actor;

        return Machine != null ? Machine.transform : transform;
    }
}
