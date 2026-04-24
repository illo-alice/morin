using UnityEngine;

public class FirstPersonPlayerAnimatorHelper : MonoBehaviour
{
    [SerializeField] private FirstPersonPlayerController _controller;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _floatDampTime = 0.12f;
    [SerializeField] private float _moveThreshold = 0.1f;
    [SerializeField] private Vector2 _walkForwardValue = new Vector2(0f, 1f);
    [SerializeField] private Vector2 _runForwardValue = new Vector2(0f, 2f);
    [SerializeField] private Vector2 _walkBackwardValue = new Vector2(0f, -1f);

    private static readonly int _vHash = Animator.StringToHash("v");
    private static readonly int _hHash = Animator.StringToHash("h");
    private static readonly int _jumpHash = Animator.StringToHash("Jump");
    private static readonly int _groundedHash = Animator.StringToHash("Grounded");
    private static readonly int _verticalVelocityHash = Animator.StringToHash("VerticalVelocity");

    private bool _jumpActive;

    private void Awake()
    {
        if (_controller == null)
            _controller = GetComponentInParent<FirstPersonPlayerController>();

        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        ResetAnimatorState();
    }

    private void LateUpdate()
    {
        if (_controller == null || _animator == null)
            return;

        var moveInput = _controller.MoveInput;
        var side = Mathf.Abs(moveInput.x) > _moveThreshold ? moveInput.x : 0f;
        var forward = GetBlendTreeForward(moveInput);

        _animator.SetFloat(_vHash, side, _floatDampTime, Time.deltaTime);
        _animator.SetFloat(_hHash, forward, _floatDampTime, Time.deltaTime);
        _animator.SetBool(_groundedHash, _controller.IsGrounded);
        _animator.SetFloat(_verticalVelocityHash, _controller.VerticalVelocity);

        if (_controller.JumpStartedThisFrame)
        {
            _jumpActive = true;
        }
        else if (_jumpActive && _controller.IsGrounded && _controller.VerticalVelocity <= 0f)
        {
            _jumpActive = false;
        }

        _animator.SetBool(_jumpHash, _jumpActive);
    }

    private void ResetAnimatorState()
    {
        if (_animator == null)
            return;

        _jumpActive = false;
        _animator.SetFloat(_vHash, 0f);
        _animator.SetFloat(_hHash, 0f);
        _animator.SetBool(_groundedHash, true);
        _animator.SetFloat(_verticalVelocityHash, 0f);
        _animator.SetBool(_jumpHash, false);
    }

    private float GetBlendTreeForward(Vector2 moveInput)
    {
        if (moveInput.y > _moveThreshold)
            return Mathf.Lerp(_walkForwardValue.y, _runForwardValue.y, _controller.SprintBlend);

        if (moveInput.y < -_moveThreshold)
            return _walkBackwardValue.y;

        return 0f;
    }
}
