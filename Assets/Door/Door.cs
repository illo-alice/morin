using UnityEngine;
using UnityEngine.Events;

public class Door : MonoBehaviour, IInteractable
{
    public UnityEvent<DoorState> OnStateChanged;
    
    private DoorState _state;
    
    public DoorState State => _state;
    
    public void Interact()
    {
        _state = _state == DoorState.Open ? DoorState.Close : DoorState.Open;
        
        OnStateChanged.Invoke(_state);
    }
}

public enum DoorState
{
    Open,
    Close
}
