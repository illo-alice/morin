using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SaveIdentity : MonoBehaviour
{
    [SerializeField] private string _id;

    public string Id => _id;

    private void Reset()
    {
        EnsureId();
    }

    private void OnValidate()
    {
        EnsureId();
    }

    [ContextMenu("Regenerate Save Id")]
    private void Regenerate()
    {
        _id = Guid.NewGuid().ToString("N");
    }

    private void EnsureId()
    {
        if (string.IsNullOrWhiteSpace(_id))
            Regenerate();
    }
}
