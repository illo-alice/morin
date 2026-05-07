using UnityEngine;

public class SpiritCagedOrbitState : FsmStateBehaviour
{
    [SerializeField] private Transform _actor;
    [SerializeField] private Vector3 _localRotationAxis = Vector3.up;
    [SerializeField] private float _rotationSpeed = 180f;
    [SerializeField] private bool _lockPosition = true;

    private Vector3 _holdPosition;

    public void SetCage(Transform center)
    {
    }

    public override void OnStateEnter()
    {
        var actor = GetActor();

        if (actor == null)
            return;

        _holdPosition = actor.position;
    }

    public override void OnStateTick()
    {
        var actor = GetActor();

        if (actor == null)
            return;

        if (_lockPosition)
            actor.position = _holdPosition;

        var axis = _localRotationAxis.sqrMagnitude > 0.0001f ? _localRotationAxis.normalized : Vector3.up;
        actor.Rotate(axis, _rotationSpeed * Time.deltaTime, Space.Self);
    }

    public override void OnStateExit()
    {
        var actor = GetActor();

        if (actor != null && _lockPosition)
            actor.position = _holdPosition;
    }

    private Transform GetActor()
    {
        if (_actor != null)
            return _actor;

        return transform;
    }
}
