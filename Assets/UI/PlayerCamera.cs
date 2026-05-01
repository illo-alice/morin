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
        instance = this;
        OnInstanceCreated.Invoke(this);
    }

    private void OnDestroy()
    {
        OnInstanceCreated.RemoveAllListeners();
    }
}
