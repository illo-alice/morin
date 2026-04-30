using UnityEngine;

public class ProceduralCableToTarget : MonoBehaviour
{
    private enum BoneForwardAxis
    {
        PositiveX,
        NegativeX,
        PositiveY,
        NegativeY,
        PositiveZ,
        NegativeZ
    }

    [Header("References")]
    [SerializeField] private Transform[] _bones;
    [SerializeField] private Transform _origin;
    [SerializeField] private Transform _target;
    [SerializeField] private Transform _tip;
    [SerializeField] private Transform _reelVisual;
    [SerializeField] private Transform _upReference;

    [Header("Shape")]
    [SerializeField, Range(0f, 1f)] private float _unrollAmount = 1f;
    [SerializeField] private float _pullOutDistance = 0.25f;
    [SerializeField] private float _sag = 0.15f;
    [SerializeField] private float _sideBend = 0f;
    [SerializeField] private float _targetBackOffset = 0.08f;

    [Header("Motion")]
    [SerializeField] private bool _animateUnroll;
    [SerializeField] private float _unrollSpeed = 1.8f;
    [SerializeField] private float _reelRotationPerMeter = 720f;

    [Header("Bones")]
    [SerializeField] private BoneForwardAxis _boneForwardAxis = BoneForwardAxis.PositiveZ;
    [SerializeField] private Vector3 _additionalRotationEuler;
    [SerializeField] private bool _keepRolledBonesOnOrigin = true;

    private float _previousVisibleLength;

    public Transform Target
    {
        get => _target;
        set => _target = value;
    }

    public float UnrollAmount
    {
        get => _unrollAmount;
        set => _unrollAmount = Mathf.Clamp01(value);
    }

    private void LateUpdate()
    {
        if (_animateUnroll)
            _unrollAmount = Mathf.MoveTowards(_unrollAmount, 1f, _unrollSpeed * Time.deltaTime);

        ApplyCable();
    }

    public void ConnectTo(Transform target)
    {
        _target = target;
        _animateUnroll = true;
    }

    public void Retract()
    {
        _animateUnroll = false;
        _unrollAmount = 0f;
        ApplyCable();
    }

    private void ApplyCable()
    {
        if (_bones == null || _bones.Length == 0 || _origin == null || _target == null)
            return;

        var visibleCount = _bones.Length == 1
            ? 1
            : Mathf.Clamp(Mathf.RoundToInt(_bones.Length * Mathf.Clamp01(_unrollAmount)), 2, _bones.Length);

        var startIndex = _bones.Length - visibleCount;

        if (_keepRolledBonesOnOrigin)
            PlaceRolledBones(startIndex);

        for (var i = startIndex; i < _bones.Length; i++)
        {
            var bone = _bones[i];

            if (bone == null)
                continue;

            var t = visibleCount <= 1 ? 1f : (float)(i - startIndex) / (visibleCount - 1);
            var position = GetCablePoint(t);
            var nextPosition = GetCablePoint(Mathf.Clamp01(t + 1f / Mathf.Max(1, visibleCount - 1)));

            bone.position = position;
            ApplyBoneRotation(bone, nextPosition - position);
        }

        UpdateTip();
        UpdateReelRotation();
    }

    private void PlaceRolledBones(int startIndex)
    {
        for (var i = 0; i < startIndex; i++)
        {
            var bone = _bones[i];

            if (bone == null)
                continue;

            bone.position = _origin.position;
            bone.rotation = _origin.rotation * Quaternion.Euler(_additionalRotationEuler);
        }
    }

    private Vector3 GetCablePoint(float t)
    {
        var p0 = _origin.position;
        var p3 = _target.position;

        var targetForward = _target.forward;
        var side = GetUpVector();
        side = Vector3.Cross(side, p3 - p0).normalized;

        if (side.sqrMagnitude < 0.0001f)
            side = _origin.right;

        var p1 = p0 + _origin.forward * _pullOutDistance;
        var p2 = p3 - targetForward * _targetBackOffset;

        var inverse = 1f - t;
        var point =
            inverse * inverse * inverse * p0 +
            3f * inverse * inverse * t * p1 +
            3f * inverse * t * t * p2 +
            t * t * t * p3;

        point += Vector3.down * (_sag * Mathf.Sin(t * Mathf.PI));
        point += side * (_sideBend * Mathf.Sin(t * Mathf.PI));

        return point;
    }

    private void ApplyBoneRotation(Transform bone, Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.000001f)
            return;

        var forwardRotation = Quaternion.LookRotation(direction.normalized, GetUpVector());
        bone.rotation = forwardRotation * GetAxisCorrection() * Quaternion.Euler(_additionalRotationEuler);
    }

    private Vector3 GetUpVector()
    {
        return _upReference != null ? _upReference.up : Vector3.up;
    }

    private Quaternion GetAxisCorrection()
    {
        return _boneForwardAxis switch
        {
            BoneForwardAxis.PositiveX => Quaternion.Euler(0f, -90f, 0f),
            BoneForwardAxis.NegativeX => Quaternion.Euler(0f, 90f, 0f),
            BoneForwardAxis.PositiveY => Quaternion.Euler(90f, 0f, 0f),
            BoneForwardAxis.NegativeY => Quaternion.Euler(-90f, 0f, 0f),
            BoneForwardAxis.NegativeZ => Quaternion.Euler(0f, 180f, 0f),
            _ => Quaternion.identity
        };
    }

    private void UpdateTip()
    {
        if (_tip == null)
            return;

        _tip.position = _target.position;
        _tip.rotation = _target.rotation;
    }

    private void UpdateReelRotation()
    {
        if (_reelVisual == null)
            return;

        var visibleLength = Vector3.Distance(_origin.position, _target.position) * _unrollAmount;
        var lengthDelta = visibleLength - _previousVisibleLength;
        _previousVisibleLength = visibleLength;

        _reelVisual.Rotate(Vector3.forward, lengthDelta * _reelRotationPerMeter, Space.Self);
    }

    private void OnValidate()
    {
        _unrollAmount = Mathf.Clamp01(_unrollAmount);
        _unrollSpeed = Mathf.Max(0f, _unrollSpeed);
    }
}
