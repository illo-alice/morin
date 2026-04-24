using UnityEngine;
using UnityEngine.Events;

public class Door : MonoBehaviour, IInteractable, IPropDeltaHandler
{
    [System.Serializable]
    private struct DoorDelta
    {
        public DoorState state;
    }

    public UnityEvent<DoorState> OnStateChanged;
    
    private DoorState _state;
    
    public DoorState State => _state;
    
    public void Interact()
    {
        SetState(_state == DoorState.Open ? DoorState.Close : DoorState.Open);
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        if (_state == DoorState.Close)
        {
            deltaJson = null;
            return false;
        }

        deltaJson = JsonUtility.ToJson(new DoorDelta
        {
            state = _state
        });
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        if (string.IsNullOrEmpty(deltaJson))
            return;

        var delta = JsonUtility.FromJson<DoorDelta>(deltaJson);
        SetState(delta.state);
    }

    private void OnDestroy()
    {
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    private void SetState(DoorState state)
    {
        _state = state;
        OnStateChanged?.Invoke(_state);
    }
}

public enum DoorState
{
    Open,
    Close
}
