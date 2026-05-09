using UnityEngine;

public class FsmHearingSensor : MonoBehaviour
{
    [SerializeField] private Transform listener;
    [SerializeField, Min(0.1f)] private float hearingRange = 12f;
    [SerializeField, Min(0f)] private float memoryDuration = 2f;
    [SerializeField] private bool requireLineOfSound;
    [SerializeField] private bool ignoreSelf = true;
    [SerializeField] private LayerMask obstructionLayers = ~0;

    public Vector3 LastHeardPosition { get; private set; }
    public GameObject LastHeardSource { get; private set; }
    public float LastHeardTime { get; private set; } = float.NegativeInfinity;
    public float LastHeardDistance { get; private set; }

    private void OnEnable()
    {
        FsmNoiseEmitter.NoiseEmitted += OnNoiseEmitted;
    }

    private void OnDisable()
    {
        FsmNoiseEmitter.NoiseEmitted -= OnNoiseEmitted;
    }

    public bool HasRecentSound(float maxAge = -1f)
    {
        float age = maxAge >= 0f ? maxAge : memoryDuration;
        return Time.time - LastHeardTime <= age;
    }

    private void OnNoiseEmitted(FsmNoiseStimulus stimulus)
    {
        if (ignoreSelf && stimulus.Source == gameObject)
            return;

        Vector3 listenerPosition = listener != null ? listener.position : transform.position;
        Vector3 toNoise = stimulus.Position - listenerPosition;
        float distance = toNoise.magnitude;
        float maxAudibleDistance = Mathf.Min(hearingRange, stimulus.Radius);

        if (distance > maxAudibleDistance)
            return;

        if (requireLineOfSound && distance > 0.001f)
        {
            if (Physics.Raycast(listenerPosition, toNoise.normalized, distance, obstructionLayers, QueryTriggerInteraction.Ignore))
                return;
        }

        LastHeardPosition = stimulus.Position;
        LastHeardSource = stimulus.Source;
        LastHeardDistance = distance;
        LastHeardTime = Time.time;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 position = listener != null ? listener.position : transform.position;
        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.2f);
        Gizmos.DrawWireSphere(position, hearingRange);

        if (HasRecentSound())
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(position, LastHeardPosition);
            Gizmos.DrawSphere(LastHeardPosition, 0.15f);
        }
    }
}
