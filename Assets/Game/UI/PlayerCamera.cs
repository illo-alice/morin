using System;
using UnityEngine;
using UnityEngine.Events;

public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    
    public Camera Value => _camera;
    
    public static PlayerCamera instance;
    
    public readonly static UnityEvent<PlayerCamera> OnInstanceCreated = new();
    
    public void Awake()
    {
        if (_camera == null)
            _camera = GetComponent<Camera>();

        instance = this;
        OnInstanceCreated.Invoke(this);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
