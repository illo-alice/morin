using UnityEngine;

public class FsmVisionSensor : MonoBehaviour
{
    [SerializeField] private Transform eye;
    [SerializeField, Min(0.1f)] private float range = 12f;
    [SerializeField, Range(1f, 360f)] private float fieldOfView = 120f;
    [SerializeField, Min(0.01f)] private float scanInterval = 0.1f;
    [SerializeField, Min(0f)] private float memoryDuration = 1.5f;
    [SerializeField] private LayerMask detectableLayers = ~0;
    [SerializeField] private LayerMask obstructionLayers = ~0;
    [SerializeField] private bool scanContinuously = true;

    private readonly Collider[] _hits = new Collider[64];
    private float _nextScanTime;

    public Transform CurrentTarget { get; private set; }
    public Vector3 LastSeenPosition { get; private set; }
    public float LastSeenTime { get; private set; } = float.NegativeInfinity;

    public bool HasVisibleTarget => CurrentTarget != null;

    private void Update()
    {
        if (!scanContinuously || !Application.isPlaying)
            return;

        if (Time.time < _nextScanTime)
            return;

        _nextScanTime = Time.time + scanInterval;
        Scan();
    }

    public bool Scan()
    {
        Vector3 origin = GetOriginPosition();
        Vector3 forward = GetForwardDirection();

        int hitCount = Physics.OverlapSphereNonAlloc(
            origin,
            range,
            _hits,
            detectableLayers,
            QueryTriggerInteraction.Collide);

        Transform bestTarget = null;
        Vector3 bestPoint = default;
        float bestDistanceSq = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            var collider = _hits[i];
            _hits[i] = null;

            if (collider == null)
                continue;

            var target = collider.attachedRigidbody != null
                ? collider.attachedRigidbody.transform
                : collider.transform;

            if (target == transform || target.IsChildOf(transform))
                continue;

            Vector3 point = collider.ClosestPoint(origin);
            Vector3 toTarget = point - origin;
            float distanceSq = toTarget.sqrMagnitude;

            if (distanceSq <= 0.0001f)
                continue;

            if (Vector3.Angle(forward, toTarget) > fieldOfView * 0.5f)
                continue;

            float distance = Mathf.Sqrt(distanceSq);
            if (Physics.Raycast(origin, toTarget.normalized, out var hit, distance, obstructionLayers, QueryTriggerInteraction.Ignore))
            {
                Transform hitTransform = hit.transform;
                if (hitTransform != target && !hitTransform.IsChildOf(target))
                    continue;
            }

            if (distanceSq < bestDistanceSq)
            {
                bestDistanceSq = distanceSq;
                bestTarget = target;
                bestPoint = point;
            }
        }

        CurrentTarget = bestTarget;

        if (bestTarget != null)
        {
            LastSeenPosition = bestPoint;
            LastSeenTime = Time.time;
            return true;
        }

        return false;
    }

    public bool HasRecentSight(float maxAge = -1f)
    {
        float age = maxAge >= 0f ? maxAge : memoryDuration;
        return Time.time - LastSeenTime <= age;
    }

    private Vector3 GetOriginPosition()
    {
        return eye != null ? eye.position : transform.position;
    }

    private Vector3 GetForwardDirection()
    {
        return eye != null ? eye.forward : transform.forward;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = GetOriginPosition();
        Vector3 forward = GetForwardDirection();

        Gizmos.color = new Color(0.2f, 0.75f, 1f, 0.2f);
        Gizmos.DrawWireSphere(origin, range);

        Vector3 left = Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f) * forward;
        Vector3 right = Quaternion.Euler(0f, fieldOfView * 0.5f, 0f) * forward;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + left * range);
        Gizmos.DrawLine(origin, origin + right * range);

        if (CurrentTarget != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(origin, CurrentTarget.position);
        }
    }
}
