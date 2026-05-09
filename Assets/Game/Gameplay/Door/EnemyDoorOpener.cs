using UnityEngine;
using UnityEngine.AI;

public class EnemyDoorOpener : MonoBehaviour
{
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private float _checkDistance = 1.2f;
    [SerializeField] private float _checkRadius = 0.35f;
    [SerializeField] private LayerMask _doorLayer;
    public bool tickOpUpdate;
    
    private void Update()
    {
        if (tickOpUpdate)
            TickTryOpenDoorOnPath(out _);
    }

    public bool TickDoorOnPath(out Door door)
    {
        door = null;
        
        var velocity = _agent.desiredVelocity;

        if (velocity.sqrMagnitude < 0.01f)
            return false;

        var direction = velocity.normalized;
        var origin = transform.position + Vector3.up * 0.8f;

        if (Physics.SphereCast(
                origin,
                _checkRadius,
                direction,
                out var hit,
                _checkDistance,
                _doorLayer))
        {
            if (hit.collider.TryGetComponent(out door))
            {
                return true;
            }
        }
        
        return false;
    }
    
    public bool TickTryOpenDoorOnPath(out Door door)
    {
        if (TickDoorOnPath(out door))
        {
            if (door.State != DoorState.Open)
            {
                door.Interact();
                return true;
            }
        }
        
        return false;
    }
}