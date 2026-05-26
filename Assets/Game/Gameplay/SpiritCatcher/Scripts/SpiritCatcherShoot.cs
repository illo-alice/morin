using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpiritCatcherShoot : MonoBehaviour
{
    private enum Mode
    {
        Capture,
        Release
    }

    [SerializeField] private Bullet _bulletPrefab;
    [SerializeField] private Transform _bulletStartPoint;
    [SerializeField, Min(0.01f)] private float _bulletReturnDuration = 0.35f;
    [SerializeField] private GameObject _spiritPrefab;
    [SerializeField, Min(0.1f)] private float _spiritReleaseDistance = 4f;
    [SerializeField, Min(0.01f)] private float _spiritReleaseDuration = 0.5f;
    [SerializeField] private LayerMask _spiritReleaseObstacleMask = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.01f)] private float _spiritReleaseRadius = 0.35f;
    [SerializeField] private Mode _mode;
    [Header("Shot Conditions")]
    [SerializeField] private SpiritCatcherAimController _aimController;
    [SerializeField] private bool _requireAimToShoot = true;
    [SerializeField] private bool _blockShotWhenMuzzleObstructed = true;
    [SerializeField] private LayerMask _muzzleBlockMask = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0f)] private float _muzzleBlockDistance = 0.45f;
    [SerializeField, Min(0f)] private float _muzzleBlockRadius = 0.12f;
    [SerializeField] private QueryTriggerInteraction _muzzleBlockTriggers = QueryTriggerInteraction.Ignore;
    
    private static readonly List<SpiritType> CapturedSpirits = new();
    private static readonly Collider[] MuzzleBlockBuffer = new Collider[16];

    private InputSystem_Actions _inputs;
    private bool _isCaptureShotActive;
    private bool _isReleasing;
    
    private void OnEnable()
    {
        _inputs ??= new InputSystem_Actions();
        _inputs.Player.Shoot.started += Shoot;
        _inputs.Player.ToggleSpiritCatcherMode.started += ToggleMode;
        _inputs.Player.Enable();
    }

    private void OnDisable()
    {
        _inputs.Player.Shoot.started -= Shoot;
        _inputs.Player.ToggleSpiritCatcherMode.started -= ToggleMode;
        _inputs.Player.Disable();
    }

    private void OnDestroy()
    {
        _inputs?.Disable();
        _inputs?.Dispose();
        _inputs = null;
    }

    private void ToggleMode(InputAction.CallbackContext _)
    {
        _mode = _mode == Mode.Capture ? Mode.Release : Mode.Capture;
    }

    private void Shoot(InputAction.CallbackContext _)
    {
        if (_isCaptureShotActive || _isReleasing)
            return;

        if (!CanShootNow())
            return;

        if (_mode == Mode.Release)
        {
            TryReleaseSpirit();
            return;
        }

        if (_bulletPrefab == null || _bulletStartPoint == null)
            return;

        _isCaptureShotActive = true;
        var bullet = Instantiate(_bulletPrefab, _bulletStartPoint.position, _bulletStartPoint.rotation);
        bullet.Initialize(transform, _bulletStartPoint, _bulletReturnDuration, CaptureSpirit, OnCaptureShotCompleted);
    }

    private void CaptureSpirit(SpiritType spiritType)
    {
        CapturedSpirits.Add(spiritType);
    }

    private void OnCaptureShotCompleted()
    {
        _isCaptureShotActive = false;
    }

    private void TryReleaseSpirit()
    {
        if (_isReleasing || _spiritPrefab == null || CapturedSpirits.Count == 0)
            return;

        var lastIndex = CapturedSpirits.Count - 1;
        var spiritType = CapturedSpirits[lastIndex];
        StartCoroutine(ReleaseSpiritRoutine(spiritType, lastIndex));
    }

    private IEnumerator ReleaseSpiritRoutine(SpiritType spiritType, int stackIndex)
    {
        _isReleasing = true;

        var instance = Instantiate(_spiritPrefab, _bulletStartPoint.position, _bulletStartPoint.rotation);
        var spirit = instance.GetComponent<SpiritNpc>();
        var machines = instance.GetComponentsInChildren<FsmStateMachine>(true);
        var colliders = instance.GetComponentsInChildren<Collider>(true);

        if (spirit != null)
            spirit.Initialize(spiritType);

        for (var i = 0; i < machines.Length; i++)
        {
            machines[i].Stop();
            machines[i].enabled = false;
        }

        for (var i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        var startPosition = _bulletStartPoint.position;
        var targetPosition = startPosition + _bulletStartPoint.forward * _spiritReleaseDistance;
        var previousPosition = startPosition;
        var elapsed = 0f;

        while (elapsed < _spiritReleaseDuration)
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / _spiritReleaseDuration);
            var nextPosition = Vector3.Lerp(startPosition, targetPosition, t);

            if (TryGetReleaseHit(previousPosition, nextPosition, out var hitPosition))
            {
                instance.transform.position = hitPosition;
                break;
            }

            instance.transform.position = nextPosition;
            previousPosition = nextPosition;
            yield return null;
        }

        if (elapsed >= _spiritReleaseDuration)
            instance.transform.position = targetPosition;

        PersistentWorldObjectUtility.RegisterSpawned(instance, _spiritPrefab);
        RemoveReleasedSpiritFromStack(spiritType, stackIndex);

        for (var i = 0; i < colliders.Length; i++)
            colliders[i].enabled = true;

        for (var i = 0; i < machines.Length; i++)
        {
            machines[i].enabled = true;
            machines[i].Play();
        }

        _isReleasing = false;
    }

    private void RemoveReleasedSpiritFromStack(SpiritType spiritType, int stackIndex)
    {
        if (stackIndex >= 0 && stackIndex < CapturedSpirits.Count && CapturedSpirits[stackIndex] == spiritType)
        {
            CapturedSpirits.RemoveAt(stackIndex);
            return;
        }

        for (var i = CapturedSpirits.Count - 1; i >= 0; i--)
        {
            if (CapturedSpirits[i] != spiritType)
                continue;

            CapturedSpirits.RemoveAt(i);
            return;
        }
    }

    public static List<int> CaptureSavedSpirits()
    {
        var spirits = new List<int>(CapturedSpirits.Count);

        for (var i = 0; i < CapturedSpirits.Count; i++)
            spirits.Add((int)CapturedSpirits[i]);

        return spirits;
    }

    public static void RestoreSavedSpirits(List<int> spirits)
    {
        CapturedSpirits.Clear();

        if (spirits == null)
            return;

        for (var i = 0; i < spirits.Count; i++)
            CapturedSpirits.Add((SpiritType)spirits[i]);
    }

    private bool TryGetReleaseHit(Vector3 from, Vector3 to, out Vector3 hitPosition)
    {
        hitPosition = to;
        var delta = to - from;
        var distance = delta.magnitude;

        if (distance <= 0.001f)
            return false;

        if (!Physics.SphereCast(
                from,
                _spiritReleaseRadius,
                delta / distance,
                out var hit,
                distance,
                _spiritReleaseObstacleMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        hitPosition = hit.point - delta.normalized * _spiritReleaseRadius;
        return true;
    }

    private bool CanShootNow()
    {
        if (_bulletStartPoint == null)
            return false;

        if (_requireAimToShoot)
        {
            ResolveAimController();

            if (_aimController == null || !_aimController.IsAiming)
                return false;
        }

        return !_blockShotWhenMuzzleObstructed || !IsMuzzleObstructed();
    }

    private void ResolveAimController()
    {
        if (_aimController != null)
            return;

        _aimController = GetComponentInParent<SpiritCatcherAimController>();

        if (_aimController == null)
            _aimController = FindFirstObjectByType<SpiritCatcherAimController>();
    }

    private bool IsMuzzleObstructed()
    {
        if (_bulletStartPoint == null || _muzzleBlockDistance <= 0f)
            return false;

        var radius = Mathf.Max(0f, _muzzleBlockRadius);
        var origin = _bulletStartPoint.position;
        var forward = _bulletStartPoint.forward;
        var ownerRoot = transform.root;
        var overlapCenter = origin + forward * Mathf.Min(radius, _muzzleBlockDistance);
        var overlapCount = Physics.OverlapSphereNonAlloc(
            overlapCenter,
            radius,
            MuzzleBlockBuffer,
            _muzzleBlockMask,
            _muzzleBlockTriggers);

        if (HasBlockingCollider(overlapCount, ownerRoot))
            return true;

        if (radius > 0f)
        {
            if (!Physics.SphereCast(
                    origin,
                    radius,
                    forward,
                    out var hit,
                    _muzzleBlockDistance,
                    _muzzleBlockMask,
                    _muzzleBlockTriggers))
            {
                return false;
            }

            return !IsOwnCollider(hit.collider, ownerRoot);
        }

        if (!Physics.Raycast(origin, forward, out var rayHit, _muzzleBlockDistance, _muzzleBlockMask, _muzzleBlockTriggers))
            return false;

        return !IsOwnCollider(rayHit.collider, ownerRoot);
    }

    private static bool HasBlockingCollider(int count, Transform ownerRoot)
    {
        for (var i = 0; i < count; i++)
        {
            if (!IsOwnCollider(MuzzleBlockBuffer[i], ownerRoot))
                return true;
        }

        return false;
    }

    private static bool IsOwnCollider(Collider target, Transform ownerRoot)
    {
        return target == null || ownerRoot != null && target.transform.root == ownerRoot;
    }
}
