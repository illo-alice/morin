using UnityEngine;

public class FsmDebugIdleState : FsmStateBehaviour
{
    [SerializeField] private Transform actor;
    [SerializeField] private bool rotateWhileIdle;
    [SerializeField] private float rotationSpeed = 45f;
    [SerializeField] private bool logStateChanges = true;

    public override void OnStateEnter()
    {
        if (logStateChanges)
            Debug.Log($"[{name}] Enter Idle", this);
    }

    public override void OnStateTick()
    {
        if (!rotateWhileIdle)
            return;

        var targetActor = GetActor();
        if (targetActor == null)
            return;

        targetActor.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }

    public override void OnStateExit()
    {
        if (logStateChanges)
            Debug.Log($"[{name}] Exit Idle", this);
    }

    private Transform GetActor()
    {
        if (actor != null)
            return actor;

        return Machine != null ? Machine.transform : transform;
    }
}
