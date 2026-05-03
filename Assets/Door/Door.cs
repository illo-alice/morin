using UnityEngine;
using UnityEngine.Events;

public class Door : MonoBehaviour, IInteractable, IPropDeltaHandler
{
    [SerializeField] private Transform _closeCheckPosition;
    [SerializeField] private float _autoCloseDistance = 2f;

    public bool blocked;
    
    public Vector3 CloseCheckPosition =>
        _closeCheckPosition != null ? _closeCheckPosition.position : transform.position;

    [System.Serializable]
    private struct DoorDelta
    {
        public DoorState state;
    }
    
    public UnityEvent<DoorState, bool> OnStateChanged;
    
    private DoorState _state = DoorState.Close;
    private PropDeltaKey _deltaId;
    
    public DoorState State => _state;
    public PropDeltaKey DeltaId => _deltaId;

    public bool ShouldCloseFor(Transform target)
    {
        return (target.position - CloseCheckPosition).sqrMagnitude >= _autoCloseDistance * _autoCloseDistance;
    }
    
    public void SetId(PropDeltaKey id)
    {
        _deltaId = id;
    }
    
    public virtual void Interact()
    {
        if (!blocked)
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
        SetState(delta.state, true);
    }

    private void OnDestroy()
    {
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    private void SetState(DoorState state, bool afterDelta = false)
    {
        _state = state;
        OnStateChanged?.Invoke(_state, afterDelta);
    }
}

public enum DoorState
{
    Open,
    Close
}
