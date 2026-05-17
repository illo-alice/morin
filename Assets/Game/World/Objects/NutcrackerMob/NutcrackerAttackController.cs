using System.Collections;
using UnityEngine;

public class NutcrackerAttackController : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private NutcrackerAttackZone _attackZone;
    [SerializeField] private string _attackName = "attack";
    [SerializeField] private string _attackIndexName = "attackIndex";
    [SerializeField] private string _speedName = "speed";
    [SerializeField] private string _attackBlendTreeStateName = "Blend Tree 0";
    [SerializeField, Min(0.01f)] private float _maxAttackSpeed = 2f;
    [SerializeField, Min(0.01f)] private float _defaultAttackAnimationDuration = 0.533f;
    [SerializeField] private NutcrackerAttackDefinition[] _attacks =
    {
        new()
        {
            minDamage = 8f,
            maxDamage = 14f,
            cooldown = 1.25f,
            damageDelay = 0.35f,
            animationDuration = 0.533f,
            animationIndex = 0
        }
    };

    private int _attackHash;
    private int _attackIndexHash;
    private int _speedHash;
    private int _attackBlendTreeStateHash;
    private float _nextAttackTime;
    private bool _damagePending;
    private Coroutine _attackRoutine;

    private void Awake()
    {
        _attackHash = Animator.StringToHash(_attackName);
        _attackIndexHash = Animator.StringToHash(_attackIndexName);
        _speedHash = Animator.StringToHash(_speedName);
        _attackBlendTreeStateHash = Animator.StringToHash(_attackBlendTreeStateName);
    }

    private void Update()
    {
        if (!_attackZone.HasTarget || _damagePending || Time.time < _nextAttackTime || _attacks.Length == 0)
            return;

        _attackRoutine = StartCoroutine(AttackRoutine(_attacks[Random.Range(0, _attacks.Length)]));
    }

    private void OnDisable()
    {
        if (_attackRoutine != null)
            StopCoroutine(_attackRoutine);

        _damagePending = false;
        SetAttackWeight(0f);
    }

    private IEnumerator AttackRoutine(NutcrackerAttackDefinition attack)
    {
        _damagePending = true;
        _nextAttackTime = Time.time + attack.cooldown;

        _animator.SetFloat(_attackIndexHash, attack.animationIndex);
        SetAttackWeight(GetAttackWeight());
        _animator.Play(_attackBlendTreeStateHash, 0, 0f);

        for (var elapsed = 0f; elapsed < attack.damageDelay; elapsed += Time.deltaTime)
        {
            SetAttackWeight(GetAttackWeight());
            yield return null;
        }

        if (_attackZone.HasTarget)
            _attackZone.Target.TakeDamage(attack.Damage);

        var animationDuration = GetAnimationDuration(attack);
        for (var elapsed = attack.damageDelay; elapsed < animationDuration; elapsed += Time.deltaTime)
        {
            SetAttackWeight(GetAttackWeight());
            yield return null;
        }

        SetAttackWeight(0f);
        _damagePending = false;
    }

    private float GetAnimationDuration(NutcrackerAttackDefinition attack)
    {
        var configuredDuration = attack.animationDuration > 0f
            ? attack.animationDuration
            : _defaultAttackAnimationDuration;

        return Mathf.Max(attack.damageDelay, configuredDuration);
    }

    private float GetAttackWeight()
    {
        var speed = _animator.GetFloat(_speedHash);
        return 1f - Mathf.Clamp01(speed / _maxAttackSpeed);
    }

    private void SetAttackWeight(float weight)
    {
        _animator.SetFloat(_attackHash, weight);
    }
}
