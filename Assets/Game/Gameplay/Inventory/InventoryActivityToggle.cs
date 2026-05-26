using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public sealed class InventoryActivityToggle : MonoBehaviour
{
    [SerializeField] private GameObject _inventoryRoot;
    [SerializeField, FormerlySerializedAs("_inventoryRect")] private RectTransform _movingInventoryRect;
    [SerializeField] private bool _startClosed = true;
    [SerializeField] private float _closedPositionX = -1200f;
    [SerializeField] private float _openedPositionX = 0f;
    [SerializeField, Min(0.01f)] private float _animationDuration = 0.25f;
    [SerializeField] private Ease _animationEase = Ease.OutCubic;

    private InputSystem_Actions _input;
    private Tween _toggleTween;
    private bool _hasActiveActivity;
    private bool _blockedPlayerInputs;
    private bool _isOpen;
    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;
    private FirstPersonPlayerController _playerController;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (_inventoryRoot == null)
            Debug.LogWarning($"{nameof(InventoryActivityToggle)} needs an inventory root reference.", this);

        if (_movingInventoryRect == null && _inventoryRoot != null)
            _movingInventoryRect = _inventoryRoot.GetComponent<RectTransform>();

        if (_startClosed)
            CloseImmediate();
        else
            OpenImmediate();
    }

    private void OnEnable()
    {
        _input ??= new InputSystem_Actions();
        _input.Player.ToggleInventory.performed -= OnTogglePerformed;
        _input.Player.ToggleInventory.performed += OnTogglePerformed;
        _input.Player.Enable();
    }

    private void OnDisable()
    {
        if (_input != null)
        {
            _input.Player.ToggleInventory.performed -= OnTogglePerformed;
            _input.Player.Disable();
        }

        CloseImmediate();
    }

    private void OnDestroy()
    {
        _toggleTween?.Kill();
        _input?.Disable();
        _input?.Dispose();
        _input = null;
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            TryOpen();
    }

    public bool TryOpen()
    {
        if (_inventoryRoot == null)
            return false;

        if (_isOpen)
            return true;

        if (!PlayerActivityManager.Instance.TryActivate(PlayerActivityKind.Inventory, this))
            return false;

        _hasActiveActivity = true;
        BlockPlayerInputs();
        _isOpen = true;

        _toggleTween?.Kill();
        SetInventoryVisible(true);
        SetInventoryPositionX(_closedPositionX);

        _toggleTween = TweenInventoryPosition(_openedPositionX);

        return true;
    }

    public void Close()
    {
        if (!_isOpen && !_hasActiveActivity)
            return;

        _isOpen = false;
        _toggleTween?.Kill();

        _toggleTween = TweenInventoryPosition(_closedPositionX)
            .OnComplete(() =>
            {
                SetInventoryVisible(false);
                UnblockPlayerInputs();
                ReleaseActivity();
            });
    }

    private void OnTogglePerformed(InputAction.CallbackContext context)
    {
        Toggle();
    }

    private void SetInventoryVisible(bool isVisible)
    {
        if (_inventoryRoot != null && _inventoryRoot.activeSelf != isVisible)
            _inventoryRoot.SetActive(isVisible);
    }

    private void SetInventoryPositionX(float positionX)
    {
        if (_movingInventoryRect == null)
            return;

        var position = _movingInventoryRect.anchoredPosition;
        position.x = positionX;
        _movingInventoryRect.anchoredPosition = position;
    }

    private Tween TweenInventoryPosition(float positionX)
    {
        if (_movingInventoryRect == null)
            return DOVirtual.DelayedCall(0f, () => { });

        return _movingInventoryRect
            .DOAnchorPosX(positionX, _animationDuration)
            .SetEase(_animationEase);
    }

    private void OpenImmediate()
    {
        _toggleTween?.Kill();
        _isOpen = true;
        SetInventoryVisible(true);
        SetInventoryPositionX(_openedPositionX);
    }

    private void CloseImmediate()
    {
        _toggleTween?.Kill();
        _isOpen = false;
        SetInventoryPositionX(_closedPositionX);
        SetInventoryVisible(false);
        UnblockPlayerInputs();
        ReleaseActivity();
    }

    private void ResolvePlayerController()
    {
        if (_playerController != null)
            return;

        _playerController = FindFirstObjectByType<FirstPersonPlayerController>();
    }

    private void BlockPlayerInputs()
    {
        if (_blockedPlayerInputs)
            return;

        ResolvePlayerController();
        _blockedPlayerInputs = true;

        if (_playerController != null)
        {
            _playerController.BlockMovement();
            _playerController.BlockCameraLook();
            _playerController.ReleaseCursor();
            return;
        }

        _previousCursorLockMode = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UnblockPlayerInputs()
    {
        if (!_blockedPlayerInputs)
            return;

        _blockedPlayerInputs = false;

        if (_playerController != null)
        {
            _playerController.UnblockMovement();
            _playerController.UnblockCameraLook();
            _playerController.LockCursorBySettings();
            return;
        }

        Cursor.lockState = _previousCursorLockMode;
        Cursor.visible = _previousCursorVisible;
    }

    private void ReleaseActivity()
    {
        if (!_hasActiveActivity)
            return;

        _hasActiveActivity = false;
        PlayerActivityManager.Current?.Deactivate(this);
    }
}
