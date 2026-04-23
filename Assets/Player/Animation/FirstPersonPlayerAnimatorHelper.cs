using UnityEngine;

public class FirstPersonPlayerAnimatorHelper : MonoBehaviour
{
    [SerializeField] private FirstPersonPlayerController _controller;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _floatDampTime = 0.12f;
    [SerializeField] private float _moveThreshold = 0.1f;
    [SerializeField] private float _walkForwardValue = 1f;
    [SerializeField] private float _runForwardValue = 2f;
    [SerializeField] private float _walkBackwardValue = -1f;

    private static readonly int VerticalHash = Animator.StringToHash("v");
    private static readonly int HorizontalHash = Animator.StringToHash("h");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int VaryHash = Animator.StringToHash("vary");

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

    private void Update()
    {
        if (_controller == null || _animator == null)
            return;

        var moveInput = _controller.MoveInput;
        var side = Mathf.Abs(moveInput.x) > _moveThreshold ? moveInput.x : 0f;
        var forward = GetBlendTreeForward(moveInput);

        _animator.SetFloat(VerticalHash, side, _floatDampTime, Time.deltaTime);
        _animator.SetFloat(HorizontalHash, forward, _floatDampTime, Time.deltaTime);

        if (_controller.JumpStartedThisFrame)
        {
            _jumpActive = true;
            _animator.SetInteger(VaryHash, moveInput.y > _moveThreshold ? 1 : 0);
        }

        if (_jumpActive && _controller.IsGrounded && _controller.VerticalVelocity <= 0f)
            _jumpActive = false;

        _animator.SetBool(JumpHash, _jumpActive);
    }

    private void ResetAnimatorState()
    {
        if (_animator == null)
            return;

        _jumpActive = false;
        _animator.SetFloat(VerticalHash, 0f);
        _animator.SetFloat(HorizontalHash, 0f);
        _animator.SetBool(JumpHash, false);
    }

    private float GetBlendTreeForward(Vector2 moveInput)
    {
        if (moveInput.y > _moveThreshold)
            return Mathf.Lerp(_walkForwardValue, _runForwardValue, _controller.SprintBlend);

        if (moveInput.y < -_moveThreshold)
            return _walkBackwardValue;

        return 0f;
    }
}
