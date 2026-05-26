using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class StealthMode : MonoBehaviour
{
    [SerializeField] private bool _stealthEnabled;
    [SerializeField] private FirstPersonPlayerController _firstPersonPlayerController;
    
    private InputSystem_Actions _inputs;

    private bool _inStealthMode;
    
    public bool InStealthMode => _inStealthMode;
    
    // Stealth settings
    [SerializeField] private float _fovOffset = -15f;

    [SerializeField, Range(0f, 1f)] private float _walkSpeedMultiplier = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _sprintSpeedMultiplier = 0.6f;
    [SerializeField, Range(0f, 1f)] private float _crouchSpeedMultiplier = 0.8f;

    [SerializeField, Range(0f, 1f)] private float _accelerationMultiplier = 0.7f;
    [SerializeField, Range(0f, 1f)] private float _airAccelerationMultiplier = 0.7f;

    [SerializeField, Range(0f, 1f)] private float _sensitivityMultiplier = 0.6f;
    
    // save

    private float _savedFOV;
    private float _savedWalkSpeed;
    private float _savedSprintSpeed;
    private float _savedCrouchSpeed;
    private float _savedAcceleration;
    private float _savedAirAcceleration;
    private float _savedSensitivity;
    
    // save

    public static StealthMode instance => G.TryGet<StealthMode>(out var instance) ? instance : null;
    
    private void Awake()
    {
        G.Register(this);
    }

    private void OnDestroy()
    {
        G.Unregister(this);
        _inputs?.Disable();
        _inputs?.Dispose();
        _inputs = null;
    }

    private void OnEnable()
    {
        if (!_stealthEnabled)
            return;

        _inputs ??= new InputSystem_Actions();
        _inputs.Player.ToggleStealth.started += ToggleStealth;
        _inputs.Player.Enable();
    }

    private void OnDisable()
    {
        if (_inputs == null)
            return;

        _inputs.Player.ToggleStealth.started -= ToggleStealth;
        _inputs.Player.Disable();
    }
    
    private void ToggleStealth(InputAction.CallbackContext obj)
    {
        if (!_stealthEnabled)
            return;

        if (!_inStealthMode)
            EnterStealthMode();
        else
            ExitStealthMode();
    }

    private void EnterStealthMode()
    {
        _inStealthMode = true;

        // save
        _savedFOV = _firstPersonPlayerController.FOV;
        _savedWalkSpeed = _firstPersonPlayerController.WalkSpeed;
        _savedSprintSpeed = _firstPersonPlayerController.SprintSpeed;
        _savedCrouchSpeed = _firstPersonPlayerController.CrouchSpeed;
        _savedAcceleration = _firstPersonPlayerController.Acceleration;
        _savedAirAcceleration = _firstPersonPlayerController.AirAcceleration;
        _savedSensitivity = _firstPersonPlayerController.MouseSensitivity;

        // apply stealth (NO HARDCODE)
        _firstPersonPlayerController.FOV = _savedFOV + _fovOffset;

        _firstPersonPlayerController.WalkSpeed *= _walkSpeedMultiplier;
        _firstPersonPlayerController.SprintSpeed *= _sprintSpeedMultiplier;
        _firstPersonPlayerController.CrouchSpeed *= _crouchSpeedMultiplier;

        _firstPersonPlayerController.Acceleration *= _accelerationMultiplier;
        _firstPersonPlayerController.AirAcceleration *= _airAccelerationMultiplier;

        _firstPersonPlayerController.MouseSensitivity *= _sensitivityMultiplier;
    }
    
    private void ExitStealthMode()
    {
        _inStealthMode = false;

        _firstPersonPlayerController.FOV = _savedFOV;
        _firstPersonPlayerController.WalkSpeed = _savedWalkSpeed;
        _firstPersonPlayerController.SprintSpeed = _savedSprintSpeed;
        _firstPersonPlayerController.CrouchSpeed = _savedCrouchSpeed;
        _firstPersonPlayerController.Acceleration = _savedAcceleration;
        _firstPersonPlayerController.AirAcceleration = _savedAirAcceleration;
        _firstPersonPlayerController.MouseSensitivity = _savedSensitivity;
    }
}
