using UnityEngine;

[DisallowMultipleComponent]
public class PropDeltaId : MonoBehaviour
{
    [SerializeField, HideInInspector] private int _id;

    public int Id => _id;
    public bool HasAssignedId => _id > 0;

    internal void Assign(int id)
    {
        _id = id;
    }
}
