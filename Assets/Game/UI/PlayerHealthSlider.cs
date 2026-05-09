using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class PlayerHealthSlider : MonoBehaviour
{
    [SerializeField] private Slider _slider;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField, Min(0.01f)] private float _smoothDuration = 0.35f;

    private PlayerHealth _boundPlayerHealth;
    private float _targetHealth;
    private bool _hasValue;

    private void Reset()
    {
        _slider = GetComponent<Slider>();
    }

    private void Awake()
    {
        _slider ??= GetComponent<Slider>();
    }

    private void OnEnable()
    {
        PlayerSpawner.PlayerSpawned += OnPlayerSpawned;

        if (_playerHealth != null)
            Bind(_playerHealth);
        else if (PlayerSpawner.CurrentPlayer != null)
            OnPlayerSpawned(PlayerSpawner.CurrentPlayer);
    }

    private void OnDisable()
    {
        PlayerSpawner.PlayerSpawned -= OnPlayerSpawned;
        Unbind();
    }

    private void Update()
    {
        if (!_hasValue || Mathf.Approximately(_slider.value, _targetHealth))
            return;

        var speed = _slider.maxValue / _smoothDuration;
        _slider.value = Mathf.MoveTowards(_slider.value, _targetHealth, speed * Time.deltaTime);
    }

    private void OnPlayerSpawned(GameObject player)
    {
        Bind(player.GetComponent<PlayerHealth>());
    }

    private void Bind(PlayerHealth playerHealth)
    {
        if (playerHealth == null || playerHealth == _boundPlayerHealth)
            return;

        Unbind();
        _boundPlayerHealth = playerHealth;
        _boundPlayerHealth.HealthChanged += OnHealthChanged;
        OnHealthChanged(_boundPlayerHealth.Health, _boundPlayerHealth.MaxHealth);
    }

    private void Unbind()
    {
        if (_boundPlayerHealth == null)
            return;

        _boundPlayerHealth.HealthChanged -= OnHealthChanged;
        _boundPlayerHealth = null;
    }

    private void OnHealthChanged(float health, float maxHealth)
    {
        _slider.minValue = 0f;
        _slider.maxValue = maxHealth;
        _targetHealth = health;

        if (_hasValue)
            return;

        _slider.value = health;
        _hasValue = true;
    }
}
