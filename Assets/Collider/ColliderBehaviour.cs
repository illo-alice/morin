using UnityEngine;
using UnityEngine.Events;

public class ColliderBehaviour : MonoBehaviour
{
    [System.Serializable]
    public class ColliderEvent : UnityEvent<Collider> { }

    [System.Serializable]
    public class CollisionEvent : UnityEvent<Collision> { }

    [Header("Trigger Events")]
    public ColliderEvent OnTriggerEntered;
    public ColliderEvent OnTriggerExited;
    public ColliderEvent OnTriggerStayed;

    [Header("Collision Events")]
    public CollisionEvent OnCollisionEntered;
    public CollisionEvent OnCollisionExited;
    public CollisionEvent OnCollisionStayed;

    private void OnTriggerEnter(Collider other)
    {
        OnTriggerEntered?.Invoke(other);
    }

    private void OnTriggerExit(Collider other)
    {
        OnTriggerExited?.Invoke(other);
    }

    private void OnTriggerStay(Collider other)
    {
        OnTriggerStayed?.Invoke(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        OnCollisionEntered?.Invoke(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        OnCollisionExited?.Invoke(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        OnCollisionStayed?.Invoke(collision);
    }
}