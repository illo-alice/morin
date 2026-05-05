using System;
using UnityEngine;
using UnityEngine.AI;

public class NutcrackerPositionDeltaHandler : MonoBehaviour, IPropDeltaHandler
{
    [SerializeField] private Transform _target;
    [SerializeField] private NavMeshAgent _agent;

    private void Reset()
    {
        _target = transform;
        _agent = GetComponent<NavMeshAgent>();
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        deltaJson = JsonUtility.ToJson(new Delta
        {
            position = _target.position,
            rotation = _target.rotation
        });
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        var delta = JsonUtility.FromJson<Delta>(deltaJson);

        if (_agent != null)
            _agent.Warp(delta.position);
        else
            _target.position = delta.position;

        _target.rotation = delta.rotation;
    }

    [Serializable]
    private struct Delta
    {
        public Vector3 position;
        public Quaternion rotation;
    }
}
