using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonPlayerController : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _cameraPivot;
    [SerializeField] private float _fov = 120f;
    [SerializeField] private float _sprintFovBoost = 8f;
    [SerializeField] private float _fovSmoothTime = 0.12f;
    [SerializeField] private bool _lockCursor = true;
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _sprintSpeed = 9f;
    [SerializeField] private bool _crouchEnabled;
    [SerializeField] private float _crouchSpeed = 2.5f;
    [SerializeField] private float _sprintRampUpSpeed = 3.5f;
    [SerializeField] private float _sprintRampDownSpeed = 5f;
    [SerializeField] private float _acceleration = 24f;
    [SerializeField] private float _airAcceleration = 8f;
    [SerializeField] private float _gravity = -28f;
    [SerializeField] private float _jumpHeight = 1.2f;
    [SerializeField] private float _standingHeight = 1.8f;
    [SerializeField] private float _crouchHeight = 1.1f;
    [SerializeField] private float _crouchTransitionSpeed = 10f;
    [SerializeField] private float _stepOffset = 0.3f;
    [SerializeField] private float _slopeLimit = 45f;
    [SerializeField] private float _mouseSensitivity = 0.08f;
    [SerializeField] private float _maxLookUpAngle = 88f;
    [SerializeField] private float _maxLookDownAngle = 88f;
    [SerializeField] private float _idleSwayAmount = 0.035f;
    [SerializeField] private float _idleSwaySpeed = 1.4f;
    [SerializeField] private float _moveBobAmount = 0.055f;
    [SerializeField] private float _moveBobSpeed = 9f;
    [SerializeField] private float _sprintBobMultiplier = 1.35f;
    [SerializeField] private float _moveBobFadeSpeed = 8f;
    [SerializeField] private float _cameraRollSmoothTime = 0.08f;
    [SerializeField] private float _cameraMotionSmoothTime = 0.06f;
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _sprintStaminaDrainPerSecond = 25f;
    [SerializeField] private float _staminaRegenPerSecond = 20f;
    [SerializeField] private float _staminaRegenDelay = 0.75f;
    [SerializeField] private UnityEvent _staminaDepleted = new();
    [SerializeField] private UnityEvent _staminaRecovered = new();

    public static FirstPersonPlayerController instance => G.TryGet<FirstPersonPlayerController>(out var instance) ? instance : null;
    
    private InputSystem_Actions _inputActions;
    private CharacterController _characterController;
    private Vector3 _horizontalVelocity;
    private Vector3 _cameraMotionVelocity;
    private Vector3 _cameraBaseLocalPosition;
    private Vector3 _standingCameraLocalPosition;
    private float _verticalVelocity;
    private float _cameraRoll;
    private float _cameraRollVelocity;
    private float _fovVelocity;
    private float _standingControllerHeight;
    private Vector3 _standingControllerCenter;
    private float _yaw;
    private float _pitch;
    private float _bobTime;
    private float _bobBlend;
    private float _sprintBlend;
    private float _stamina;
    private float _lastStaminaUseTime;
    private bool _staminaWasDepleted;
    private Vector2 _moveInput;
    private bool _jumpStartedThisFrame;
    private bool _isSprinting;
    private bool _isCrouching;
    private bool _movementBlocked;
    private bool _cameraLookBlocked;
    private bool _cursorReleased;
    private bool _cameraExternalOverride;

    private InputSystem_Actions.PlayerActions PlayerActions => _inputActions.Player;
    public event Action<float, float> StaminaChanged;

    public float CurrentStamina => _stamina;
    public float MaxStamina => Mathf.Max(0f, _maxStamina);
    public float StaminaPercent => _maxStamina <= 0f ? 1f : Mathf.Clamp01(_stamina / _maxStamina);
    public bool IsStaminaDepleted => _staminaWasDepleted;
    public UnityEvent StaminaDepleted => _staminaDepleted;
    public UnityEvent StaminaRecovered => _staminaRecovered;
    public Vector2 MoveInput => _moveInput;
    public bool IsGrounded => _characterController != null && _characterController.isGrounded;
    public bool JumpStartedThisFrame => _jumpStartedThisFrame;
    public bool IsSprintingNow => _isSprinting;
    public bool IsCrouchingNow => _isCrouching;
    public float SprintBlend => _sprintBlend;
    public Vector3 Velocity => _characterController != null ? _characterController.velocity : Vector3.zero;
    public float VerticalVelocity => _verticalVelocity;
    public bool ControlsEnabled => !_movementBlocked && !_cameraLookBlocked;
    public bool IsMovementBlocked => _movementBlocked;
    public bool IsCameraLookBlocked => _cameraLookBlocked;
    public bool IsCursorReleased => _cursorReleased;

    public float FOV
    {
        get => _fov;

        set => _fov = value;
    }
    public float WalkSpeed
    {
        get => _walkSpeed;
        set => _walkSpeed = Mathf.Max(0f, value);
    }

    public float SprintSpeed
    {
        get => _sprintSpeed;
        set => _sprintSpeed = Mathf.Max(0f, value);
    }

    public float CrouchSpeed
    {
        get => _crouchSpeed;
        set => _crouchSpeed = Mathf.Max(0f, value);
    }

    public float Acceleration
    {
        get => _acceleration;
        set => _acceleration = Mathf.Max(0f, value);
    }

    public float AirAcceleration
    {
        get => _airAcceleration;
        set => _airAcceleration = Mathf.Max(0f, value);
    }

    public float SprintRampUpSpeed
    {
        get => _sprintRampUpSpeed;
        set => _sprintRampUpSpeed = Mathf.Max(0f, value);
    }

    public float SprintRampDownSpeed
    {
        get => _sprintRampDownSpeed;
        set => _sprintRampDownSpeed = Mathf.Max(0f, value);
    }

    public float MouseSensitivity
    {
        get => _mouseSensitivity;
        set => _mouseSensitivity = Mathf.Max(0f, value);
    }

    private void Awake()
    {
        G.Register(this);
        
        _characterController = GetComponent<CharacterController>();
        _stamina = Mathf.Max(0f, _maxStamina);
        NotifyStaminaChanged();
        ResolveCameraReferences();
        CacheControllerShape();
        CacheRotation();
        ApplyFov();
        ApplyCursorSettings();
    }

    private void OnEnable()
    {
        _inputActions ??= new InputSystem_Actions();
        PlayerActions.Enable();
        
        CacheRotation();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
            PlayerActions.Disable();
    }

    private void OnDestroy()
    {
        G.Unregister(this);
        _inputActions?.Disable();
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private void Update()
    {
        if (!_cameraExternalOverride && !_cameraLookBlocked)
            ApplyLook();

        if (_cameraExternalOverride)
        {
            ClearMovementInputFlags();
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            return;
        }

        ApplyMovement();

        ApplyCameraMotion();
        ApplyDynamicFov();
    }

    public void SyncRotationWithTransform()
    {
        CacheRotation();
    }
    
    public void EnablePlayerControl()
    {
        UnblockMovement();
        UnblockCameraLook();
        LockCursorBySettings();
    }

    public void DisablePlayerControl()
    {
        BlockMovement();
        BlockCameraLook();
        ReleaseCursor();
    }

    public void SetPlayerControlEnabled(bool enabled)
    {
        if (enabled)
            EnablePlayerControl();
        else
            DisablePlayerControl();
    }

    public void BlockMovement()
    {
        SetMovementBlocked(true);
    }

    public void UnblockMovement()
    {
        SetMovementBlocked(false);
    }

    public void SetMovementBlocked(bool blocked)
    {
        if (_movementBlocked == blocked)
            return;

        _movementBlocked = blocked;

        if (_movementBlocked)
            ClearMovementInputFlags();
    }

    public void BlockCameraLook()
    {
        SetCameraLookBlocked(true);
    }

    public void UnblockCameraLook()
    {
        SetCameraLookBlocked(false);
    }

    public void SetCameraLookBlocked(bool blocked)
    {
        _cameraLookBlocked = blocked;
    }

    public void ReleaseCursor()
    {
        _cursorReleased = true;
        ApplyCursorSettings();
    }

    public void LockCursorBySettings()
    {
        _cursorReleased = false;
        ApplyCursorSettings();
    }

    public void ApplyFovFromPlayerPrefs()
    {
        ApplyFov();
    }

    public void SetStamina(float stamina)
    {
        _stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
        _staminaWasDepleted = _stamina <= 0f && MaxStamina > 0f;
        NotifyStaminaChanged();
    }

    public void BeginCameraExternalOverride()
    {
        _cameraExternalOverride = true;
        _cameraMotionVelocity = Vector3.zero;
        _cameraRollVelocity = 0f;
        _fovVelocity = 0f;
    }

    public void EndCameraExternalOverride()
    {
        _cameraExternalOverride = false;
        CacheRotation();

        if (_cameraPivot != null)
        {
            _cameraBaseLocalPosition = _cameraPivot.localPosition;
            _standingCameraLocalPosition = _cameraBaseLocalPosition;
        }

        ApplyFov();
    }

    public void ApplyFov()
    {
        if (_camera == null)
            return;

        _camera.fieldOfView = Mathf.Clamp(_fov, 1f, 179f);
    }

    public void ApplyCursorSettingsFromPlayerPrefs()
    {
        ApplyCursorSettings();
    }

    public void ApplyCursorSettings()
    {
        if (_cursorReleased)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        Cursor.lockState = _lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_lockCursor;
    }

    private void ResolveCameraReferences()
    {
        if (_camera == null)
            _camera = GetComponentInChildren<Camera>();

        if (_camera == null)
            _camera = Camera.main;

        if (_camera != null && _cameraPivot == null)
            _cameraPivot = _camera.transform;

        if (_cameraPivot != null)
        {
            _cameraBaseLocalPosition = _cameraPivot.localPosition;
            _standingCameraLocalPosition = _cameraBaseLocalPosition;
        }
    }

    private void CacheRotation()
    {
        _yaw = transform.eulerAngles.y;

        if (_cameraPivot != null)
            _pitch = NormalizeAngle(_cameraPivot.localEulerAngles.x);
    }

    private void ApplyLook()
    {
        var lookInput = PlayerActions.Look.ReadValue<Vector2>();
        var sensitivity = Mathf.Max(0f, _mouseSensitivity);

        _yaw += lookInput.x * sensitivity;
        _pitch -= lookInput.y * sensitivity;
        _pitch = Mathf.Clamp(_pitch, -GetMaxLookUpAngle(), GetMaxLookDownAngle());

        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
    }

    private void ApplyMovement()
    {
        var moveInput = _movementBlocked ? Vector2.zero : PlayerActions.Move.ReadValue<Vector2>();
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        _moveInput = moveInput;
        _jumpStartedThisFrame = false;

        var wishDirection = transform.forward * moveInput.y + transform.right * moveInput.x;
        var grounded = _characterController.isGrounded;
        var crouching = !_movementBlocked && IsCrouching();
        _isCrouching = crouching;
        var sprinting = UpdateStamina(!_movementBlocked && IsSprinting(moveInput, crouching));
        _isSprinting = sprinting;
        UpdateSprintBlend(sprinting);
        var speed = GetMoveSpeed(sprinting, crouching);
        var targetVelocity = wishDirection * Mathf.Max(0f, speed);
        var acceleration = grounded ? _acceleration : _airAcceleration;

        ApplyCrouch(crouching);
        UpdateCharacterControllerSettings(grounded);

        _horizontalVelocity = Vector3.MoveTowards(
            _horizontalVelocity,
            targetVelocity,
            Mathf.Max(0f, acceleration) * Time.deltaTime
        );

        if (grounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        if (!_movementBlocked && grounded && !crouching && PlayerActions.Jump.WasPressedThisFrame())
        {
            _verticalVelocity = Mathf.Sqrt(Mathf.Max(0f, _jumpHeight) * -2f * _gravity);
            _jumpStartedThisFrame = true;
        }

        _verticalVelocity += _gravity * Time.deltaTime;

        var velocity = _horizontalVelocity + Vector3.up * _verticalVelocity;
        var collisionFlags = _characterController.Move(velocity * Time.deltaTime);

        if ((collisionFlags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
            _verticalVelocity = 0f;
    }

    private void ClearMovementInputFlags()
    {
        _moveInput = Vector2.zero;
        _jumpStartedThisFrame = false;
        _isSprinting = false;
        _isCrouching = false;
    }

    private void ApplyCameraMotion()
    {
        if (_cameraPivot == null)
            return;

        var planarSpeed = _movementBlocked
            ? 0f
            : new Vector3(_characterController.velocity.x, 0f, _characterController.velocity.z).magnitude;
        var moveBobMultiplier = Mathf.Lerp(1f, _sprintBobMultiplier, _sprintBlend);
        var shouldBob = !_movementBlocked && _characterController.isGrounded && planarSpeed > 0.1f;

        if (shouldBob)
            _bobTime += Time.deltaTime * _moveBobSpeed * moveBobMultiplier;

        _bobBlend = Mathf.MoveTowards(
            _bobBlend,
            shouldBob ? 1f : 0f,
            Mathf.Max(0.1f, _moveBobFadeSpeed) * Time.deltaTime
        );

        var idleTime = Time.time * _idleSwaySpeed;
        var idleAmount = Mathf.Max(0f, _idleSwayAmount);
        var bobAmount = Mathf.Max(0f, _moveBobAmount);
        var idleOffset = new Vector3(
            Mathf.Sin(idleTime * 0.7f) * idleAmount,
            Mathf.Sin(idleTime) * idleAmount,
            0f
        );
        var bobOffset = new Vector3(
            Mathf.Cos(_bobTime * 0.5f) * bobAmount * 0.45f,
            Mathf.Abs(Mathf.Sin(_bobTime)) * bobAmount,
            0f
        ) * _bobBlend;

        var bobRoll = Mathf.Sin(_bobTime) * bobAmount * 18f * _bobBlend;
        var targetRoll = Mathf.Sin(idleTime * 0.6f) * idleAmount * 8f + bobRoll;
        _cameraRoll = Mathf.SmoothDampAngle(
            _cameraRoll,
            targetRoll,
            ref _cameraRollVelocity,
            Mathf.Max(0.001f, _cameraRollSmoothTime)
        );
        var targetLocalPosition = _cameraBaseLocalPosition + idleOffset + bobOffset;
        _cameraPivot.localPosition = Vector3.SmoothDamp(
            _cameraPivot.localPosition,
            targetLocalPosition,
            ref _cameraMotionVelocity,
            Mathf.Max(0.001f, _cameraMotionSmoothTime)
        );
        _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, -_cameraRoll);
    }

    private void ApplyDynamicFov()
    {
        if (_camera == null)
            return;

        var targetFov = Mathf.Clamp(_fov + _sprintFovBoost * _sprintBlend, 1f, 179f);
        _camera.fieldOfView = Mathf.SmoothDamp(
            _camera.fieldOfView,
            targetFov,
            ref _fovVelocity,
            Mathf.Max(0.001f, _fovSmoothTime)
        );
    }

    private void UpdateSprintBlend(bool sprinting)
    {
        var speed = sprinting ? _sprintRampUpSpeed : _sprintRampDownSpeed;
        _sprintBlend = Mathf.MoveTowards(_sprintBlend, sprinting ? 1f : 0f, Mathf.Max(0.01f, speed) * Time.deltaTime);
    }

    private bool IsSprinting(Vector2 moveInput, bool crouching)
    {
        return !crouching &&
               _stamina > 0f &&
               PlayerActions.Sprint.IsPressed() &&
               moveInput.y > 0.1f;
    }

    private bool IsCrouching()
    {
        return _crouchEnabled && PlayerActions.Crouch.IsPressed();
    }

    private float GetMoveSpeed(bool sprinting, bool crouching)
    {
        if (crouching)
            return _crouchSpeed;

        if (!sprinting && _sprintBlend <= 0f)
            return _walkSpeed;

        return Mathf.Lerp(_walkSpeed, _sprintSpeed, _sprintBlend);
    }

    private bool UpdateStamina(bool wantsToSprint)
    {
        var maxStamina = Mathf.Max(0f, _maxStamina);
        var previousStamina = _stamina;

        if (maxStamina <= 0f)
            return wantsToSprint;

        if (wantsToSprint)
        {
            _lastStaminaUseTime = Time.time;
            _stamina = Mathf.Max(0f, _stamina - Mathf.Max(0f, _sprintStaminaDrainPerSecond) * Time.deltaTime);
            _staminaWasDepleted = false;

            if (_stamina <= 0f)
            {
                NotifyStaminaChanged(previousStamina);
                _staminaDepleted.Invoke();
                _staminaWasDepleted = true;
                return false;
            }

            NotifyStaminaChanged(previousStamina);
            return true;
        }

        if (Time.time - _lastStaminaUseTime < Mathf.Max(0f, _staminaRegenDelay))
            return false;

        var wasBelowMax = _stamina < maxStamina;
        _stamina = Mathf.Min(maxStamina, _stamina + Mathf.Max(0f, _staminaRegenPerSecond) * Time.deltaTime);

        if (_staminaWasDepleted && wasBelowMax && _stamina > 0f)
        {
            _staminaWasDepleted = false;
            _staminaRecovered.Invoke();
        }

        NotifyStaminaChanged(previousStamina);
        return false;
    }

    private void NotifyStaminaChanged(float previousStamina)
    {
        if (!Mathf.Approximately(previousStamina, _stamina))
            NotifyStaminaChanged();
    }

    private void NotifyStaminaChanged()
    {
        StaminaChanged?.Invoke(_stamina, MaxStamina);
    }

    private void CacheControllerShape()
    {
        _standingControllerHeight = _characterController.height > 0f ? _characterController.height : _standingHeight;
        _standingControllerCenter = _characterController.center;
    }

    private void UpdateCharacterControllerSettings(bool grounded)
    {
        _characterController.stepOffset = Mathf.Max(0f, _stepOffset);
        _characterController.slopeLimit = Mathf.Clamp(_slopeLimit, 0f, 90f);

        if (!grounded)
            _characterController.stepOffset = 0f;
    }

    private void ApplyCrouch(bool crouching)
    {
        var standingHeight = Mathf.Max(0.1f, _standingHeight);
        var crouchHeight = Mathf.Clamp(_crouchHeight, 0.1f, standingHeight);
        var targetHeight = crouching ? crouchHeight : standingHeight;
        var height = Mathf.MoveTowards(
            _characterController.height,
            targetHeight,
            Mathf.Max(0.1f, _crouchTransitionSpeed) * Time.deltaTime
        );
        var heightDelta = _standingControllerHeight - height;

        _characterController.height = height;
        _characterController.center = _standingControllerCenter - Vector3.up * (heightDelta * 0.5f);

        if (_cameraPivot != null)
        {
            var crouchCameraOffset = heightDelta * 0.5f;
            var targetCameraBase = _standingCameraLocalPosition - Vector3.up * crouchCameraOffset;

            _cameraBaseLocalPosition = new Vector3(
                _standingCameraLocalPosition.x,
                Mathf.MoveTowards(
                    _cameraBaseLocalPosition.y,
                    targetCameraBase.y,
                    Mathf.Max(0.1f, _crouchTransitionSpeed) * Time.deltaTime
                ),
                _standingCameraLocalPosition.z
            );
        }
    }

    private static float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }

    private float GetMaxLookUpAngle()
    {
        return Mathf.Clamp(_maxLookUpAngle, 0f, 90f);
    }

    private float GetMaxLookDownAngle()
    {
        return Mathf.Clamp(_maxLookDownAngle, 0f, 90f);
    }
}
