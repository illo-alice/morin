using UnityEngine;

public abstract class FsmBehaviourBase : MonoBehaviour
{
    public FsmStateMachine Machine { get; private set; }
    public GameObject OwnerObject => Machine != null ? Machine.gameObject : gameObject;
    public FsmStateBehaviour CurrentState => Machine != null ? Machine.CurrentState : null;
    public FsmStateBehaviour PreviousState => Machine != null ? Machine.PreviousState : null;
    public float TimeInCurrentState => Machine != null ? Machine.TimeInState : 0f;
    public bool IsCurrentStateActive => Machine != null && ReferenceEquals(CurrentState, this);

    internal void SetMachine(FsmStateMachine machine)
    {
        if (Machine == machine)
            return;

        Machine = machine;
        OnMachineAssigned(machine);
    }

    protected virtual void OnMachineAssigned(FsmStateMachine machine)
    {
    }

    protected T GetMachineComponent<T>() where T : Component
    {
        return Machine != null ? Machine.GetComponent<T>() : GetComponent<T>();
    }

    protected T GetMachineComponentInChildren<T>(bool includeInactive = true) where T : Component
    {
        return Machine != null
            ? Machine.GetComponentInChildren<T>(includeInactive)
            : GetComponentInChildren<T>(includeInactive);
    }

    protected T GetMachineComponentInParent<T>(bool includeInactive = true) where T : Component
    {
        return Machine != null
            ? Machine.GetComponentInParent<T>(includeInactive)
            : GetComponentInParent<T>(includeInactive);
    }

    protected bool TryGetMachineComponent<T>(out T component) where T : Component
    {
        component = GetMachineComponent<T>();
        return component != null;
    }
}
