using UnityEngine;

public class Cover : MonoBehaviour
{
    [SerializeField] private Transform _point;
    
    public Transform Point => _point;

    [SerializeField] private Door _door;
    
    public Door Door => _door;
}
