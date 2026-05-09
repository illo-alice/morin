using System.Collections;
using System;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] private ColliderBehaviour _catchZone;
    [SerializeField] private LayerMask _hitLayer;
    [SerializeField] private float _speed;
    [SerializeField] private float _maxDistance;
    
    private Vector3 _startPosition;
    private Rigidbody _rigidbody;
    private Collider[] _colliders;
    private Transform _returnTarget;
    private float _returnDuration = 0.35f;
    private bool _isDestroyed;
    private bool _isReturning;
    private bool _isCompleted;
    private bool _hasCapturedSpirit;
    private SpiritType _capturedSpiritType;
    private Action<SpiritType> _spiritCaptured;
    private Action _completed;
    
    public void Awake()
    {
        _startPosition = transform.position;
        _rigidbody = GetComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>();

        SetupRigidbody();
        _catchZone.OnCollisionEntered.AddListener(DoInZone);
    }

    public void Initialize(
        Transform ignoredRoot,
        Transform returnTarget,
        float returnDuration,
        Action<SpiritType> spiritCaptured = null,
        Action completed = null)
    {
        _returnTarget = returnTarget;
        _returnDuration = Mathf.Max(0.01f, returnDuration);
        _spiritCaptured = spiritCaptured;
        _completed = completed;
        IgnoreCollisionsWith(ignoredRoot);
    }

    private void FixedUpdate()
    {
        if (_isReturning)
            return;

        if ((transform.position - _startPosition).sqrMagnitude >= _maxDistance * _maxDistance)
        {
            DestroyBullet();
            return;
        }

        if (_rigidbody != null)
            _rigidbody.linearVelocity = transform.forward * _speed;
    }

    private void DoInZone(Collision other)
    {
        if (_isDestroyed)
            return;

        if (((1 << other.gameObject.layer) & _hitLayer) == 0)
        {
            DestroyBullet();
            return;
        }

        var hitObject = GetHitObject(other);
        var spirit = hitObject.GetComponentInParent<SpiritNpc>();
        var hits = hitObject.GetComponentsInChildren<IHittable>();
        
        foreach (var hit in hits)
        {
            hit.Hit();
        }

        if (spirit != null)
        {
            _hasCapturedSpirit = true;
            _capturedSpiritType = spirit.SpiritType;
            spirit.RemoveFromPersistence();
        }
        
        StartReturn(hitObject.transform);
    }

    private GameObject GetHitObject(Collision collision)
    {
        if (collision.rigidbody != null)
            return collision.rigidbody.gameObject;

        return collision.gameObject;
    }

    private void StartReturn(Transform capturedTarget)
    {
        if (_isReturning)
            return;

        _isReturning = true;
        StopBulletPhysics();
        CaptureTarget(capturedTarget);
        StartCoroutine(ReturnRoutine());
    }

    private IEnumerator ReturnRoutine()
    {
        var elapsed = 0f;
        var fromPosition = transform.position;

        while (elapsed < _returnDuration && _returnTarget != null)
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / _returnDuration);
            transform.position = Vector3.Lerp(fromPosition, _returnTarget.position, t);
            yield return null;
        }

        if (_returnTarget != null)
            transform.position = _returnTarget.position;

        CommitCapturedSpirit();
        DestroyBullet();
    }

    private void SetupRigidbody()
    {
        if (_rigidbody == null)
            return;

        _rigidbody.useGravity = false;
        _rigidbody.isKinematic = false;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
    }

    private void StopBulletPhysics()
    {
        if (_rigidbody == null)
            return;

        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _rigidbody.isKinematic = true;
    }

    private void CaptureTarget(Transform capturedTarget)
    {
        if (capturedTarget == null)
            return;

        capturedTarget.SetParent(transform, true);

        var targetRigidbody = capturedTarget.GetComponent<Rigidbody>();

        if (targetRigidbody != null)
        {
            targetRigidbody.linearVelocity = Vector3.zero;
            targetRigidbody.angularVelocity = Vector3.zero;
            targetRigidbody.isKinematic = true;
        }

        var targetColliders = capturedTarget.GetComponentsInChildren<Collider>();

        for (var i = 0; i < targetColliders.Length; i++)
            targetColliders[i].enabled = false;

        for (var i = 0; i < _colliders.Length; i++)
            _colliders[i].enabled = false;
    }

    private void IgnoreCollisionsWith(Transform ignoredRoot)
    {
        if (ignoredRoot == null || _colliders == null)
            return;

        var ignoredColliders = ignoredRoot.GetComponentsInChildren<Collider>();

        for (var i = 0; i < _colliders.Length; i++)
        {
            var bulletCollider = _colliders[i];

            if (bulletCollider == null)
                continue;

            for (var j = 0; j < ignoredColliders.Length; j++)
            {
                var ignoredCollider = ignoredColliders[j];

                if (ignoredCollider != null)
                    Physics.IgnoreCollision(bulletCollider, ignoredCollider);
            }
        }
    }

    private void DestroyBullet()
    {
        if (_isDestroyed)
            return;

        _isDestroyed = true;
        Complete();
        Destroy(gameObject);
    }

    private void CommitCapturedSpirit()
    {
        if (!_hasCapturedSpirit)
            return;

        _hasCapturedSpirit = false;
        _spiritCaptured?.Invoke(_capturedSpiritType);
    }

    private void Complete()
    {
        if (_isCompleted)
            return;

        _isCompleted = true;
        _completed?.Invoke();
    }

    private void OnDestroy()
    {
        _catchZone.OnCollisionEntered.RemoveListener(DoInZone);
        Complete();
    }
}

public interface IHittable
{
    void Hit();
}
