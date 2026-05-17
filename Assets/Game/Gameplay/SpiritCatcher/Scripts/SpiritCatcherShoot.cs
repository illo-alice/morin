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
    
    private static readonly List<SpiritType> CapturedSpirits = new();

    private InputSystem_Actions _inputs;
    private bool _isCaptureShotActive;
    private bool _isReleasing;
    
    private void OnEnable()
    {
        _inputs ??= new InputSystem_Actions();
        _inputs.Player.Shoot.started += Shoot;
        _inputs.Player.ToggleSpiritCatcherMode.started += ToggleMode;
        _inputs.Enable();
    }

    private void OnDisable()
    {
        _inputs.Player.Shoot.started -= Shoot;
        _inputs.Player.ToggleSpiritCatcherMode.started -= ToggleMode;
        _inputs.Disable();
    }

    private void ToggleMode(InputAction.CallbackContext _)
    {
        _mode = _mode == Mode.Capture ? Mode.Release : Mode.Capture;
    }

    private void Shoot(InputAction.CallbackContext _)
    {
        if (_isCaptureShotActive || _isReleasing)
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

}
