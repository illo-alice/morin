using System;
using UnityEngine;

public class NutcrackerFsmStateDeltaHandler : MonoBehaviour, IPropDeltaHandler
{
    [SerializeField] private FsmStateMachine _machine;

    private void Reset()
    {
        _machine = GetComponent<FsmStateMachine>();
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        _machine.TryGetNodeForState(_machine.CurrentState, out var node);
        deltaJson = JsonUtility.ToJson(new Delta
        {
            currentNodeId = node != null ? node.Id : _machine.StartNodeId
        });
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        var delta = JsonUtility.FromJson<Delta>(deltaJson);
        _machine.TrySetState(delta.currentNodeId);
    }

    [Serializable]
    private struct Delta
    {
        public string currentNodeId;
    }
}
