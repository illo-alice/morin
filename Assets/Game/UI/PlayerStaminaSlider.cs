using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class PlayerStaminaSlider : MonoBehaviour
{
    [SerializeField] private Slider _slider;
    [SerializeField] private FirstPersonPlayerController _playerController;
    private FirstPersonPlayerController _boundPlayerController;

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

        if (_playerController != null)
            Bind(_playerController);
        else if (PlayerSpawner.CurrentPlayer != null)
            OnPlayerSpawned(PlayerSpawner.CurrentPlayer);
    }

    private void OnDisable()
    {
        PlayerSpawner.PlayerSpawned -= OnPlayerSpawned;
        Unbind();
    }

    private void OnPlayerSpawned(GameObject player)
    {
        Bind(player.GetComponentInChildren<FirstPersonPlayerController>(true));
    }

    private void Bind(FirstPersonPlayerController playerController)
    {
        if (playerController == null || playerController == _boundPlayerController)
            return;

        Unbind();
        _boundPlayerController = playerController;
        _boundPlayerController.StaminaChanged += OnStaminaChanged;
        OnStaminaChanged(_boundPlayerController.CurrentStamina, _boundPlayerController.MaxStamina);
    }

    private void Unbind()
    {
        if (_boundPlayerController == null)
            return;

        _boundPlayerController.StaminaChanged -= OnStaminaChanged;
        _boundPlayerController = null;
    }

    private void OnStaminaChanged(float stamina, float maxStamina)
    {
        _slider.minValue = 0f;
        _slider.maxValue = maxStamina;
        _slider.value = stamina;
    }
}
