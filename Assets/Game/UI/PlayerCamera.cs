using System;
using UnityEngine;
using UnityEngine.Events;

public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    
    public Camera Value => _camera;
    
    public static PlayerCamera instance => G.TryGet<PlayerCamera>(out var instance) ? instance : null;
    
    public readonly static UnityEvent<PlayerCamera> OnInstanceCreated = new();
    
    public void Awake()
    {
        if (_camera == null)
            _camera = GetComponent<Camera>();

        G.Register(this);
        OnInstanceCreated.Invoke(this);
    }

    private void OnDestroy()
    {
        G.Unregister(this);
    }
}
