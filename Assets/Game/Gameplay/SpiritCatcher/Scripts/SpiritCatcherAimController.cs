using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class SpiritCatcherAimController : MonoBehaviour
{
    [SerializeField] private TwoBoneIKConstraint _aimIk;
    [SerializeField, Min(0.01f)] private float _aimBlendSpeed = 8f;

    private SpiritCatcherVisualController _visualController;
    private float _aimWeight;
    private bool _isSpiritCatcherActive;

    public bool IsAiming => _isSpiritCatcherActive && IsAimPressed();

    private void OnEnable()
    {
        BindVisualController();
        RefreshActiveState();
        SetConstraintWeight(_aimIk, 0f);
    }

    private void OnDisable()
    {
        UnbindVisualController();
        _aimWeight = 0f;
        _isSpiritCatcherActive = false;
        SetConstraintWeight(_aimIk, 0f);
    }

    private void Update()
    {
        var targetWeight = _isSpiritCatcherActive && IsAimPressed() ? 1f : 0f;
        _aimWeight = Mathf.MoveTowards(_aimWeight, targetWeight, _aimBlendSpeed * Time.deltaTime);
        SetConstraintWeight(_aimIk, _aimWeight);
    }

    private void BindVisualController()
    {
        if (_visualController == null)
            _visualController = GetComponentInChildren<SpiritCatcherVisualController>(true);

        if (_visualController == null)
            return;

        _visualController.ActiveStateChanged -= OnActiveStateChanged;
        _visualController.ActiveStateChanged += OnActiveStateChanged;
    }

    private void UnbindVisualController()
    {
        if (_visualController == null)
            return;

        _visualController.ActiveStateChanged -= OnActiveStateChanged;
    }

    private void RefreshActiveState()
    {
        BindVisualController();
        OnActiveStateChanged(_visualController != null && _visualController.IsActive);
    }

    private void OnActiveStateChanged(bool isActive)
    {
        _isSpiritCatcherActive = isActive;

        if (!_isSpiritCatcherActive)
            _aimWeight = 0f;
    }

    private static bool IsAimPressed()
    {
        return Mouse.current != null && Mouse.current.rightButton.isPressed;
    }

    private static void SetConstraintWeight(TwoBoneIKConstraint constraint, float weight)
    {
        if (constraint != null)
            constraint.weight = Mathf.Clamp01(weight);
    }
}
