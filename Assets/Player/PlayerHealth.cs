using System;
using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField, Min(1f)] private float _maxHealth = 100f;
    [SerializeField] private PlayerHealthChangedEvent _healthChanged;
    [SerializeField] private UnityEvent _died;

    private float _health;

    public float Health => _health;
    public float MaxHealth => _maxHealth;
    public bool IsDead => _health <= 0f;
    public event Action<float, float> HealthChanged;

    private void Awake()
    {
        _health = _maxHealth;
        NotifyHealthChanged();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        _health = Mathf.Max(0f, _health - amount);
        NotifyHealthChanged();

        if (IsDead)
            _died?.Invoke();
    }

    private void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(_health, _maxHealth);
        _healthChanged?.Invoke(_health, _maxHealth);
    }
}

[Serializable]
public class PlayerHealthChangedEvent : UnityEvent<float, float>
{
}
