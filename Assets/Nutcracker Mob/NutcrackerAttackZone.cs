using UnityEngine;

public class NutcrackerAttackZone : MonoBehaviour
{
    public IDamageable Target { get; private set; }
    public Transform TargetTransform { get; private set; }
    public bool HasTarget => Target != null;

    private void OnTriggerEnter(Collider other)
    {
        if (Target == null && other.GetComponentInParent<IDamageable>() is { } damageable)
        {
            Target = damageable;
            TargetTransform = other.transform.root;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<IDamageable>() == Target)
        {
            Target = null;
            TargetTransform = null;
        }
    }
}
