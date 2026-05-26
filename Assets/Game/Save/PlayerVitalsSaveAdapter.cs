using System;
using System.Collections;
using UnityEngine;

public sealed class PlayerVitalsSaveAdapter : MonoBehaviour, ISaveable, ISaveKeyProvider, IRoutineBootable
{
    private const string SaveKeyValue = "player.vitals";

    [SerializeField] private int _bootSequenceNumber = 11;
    [SerializeField] private bool _loadDuringBoot = true;

    public int BootSequenceNumber => _bootSequenceNumber;
    public string SaveKey => SaveKeyValue;

    public IEnumerator Boot(Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Loading player vitals"));

        if (_loadDuringBoot && SaveManager.Instance != null)
            SaveManager.Instance.TryRestore(this);

        onProgress?.Invoke(new BootProgress(1f, "Player vitals loaded"));
        yield return null;
    }

    public bool TryCaptureSave(out string json)
    {
        if (!TryGetPlayerVitals(out var health, out var controller))
        {
            json = null;
            return false;
        }

        json = JsonUtility.ToJson(new State
        {
            health = health != null ? health.Health : 0f,
            maxHealth = health != null ? health.MaxHealth : 0f,
            stamina = controller != null ? controller.CurrentStamina : 0f,
            maxStamina = controller != null ? controller.MaxStamina : 0f
        });
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json) || !TryGetPlayerVitals(out var health, out var controller))
            return;

        var state = JsonUtility.FromJson<State>(json);

        if (health != null)
            health.SetHealth(state.health);

        if (controller != null)
            controller.SetStamina(state.stamina);
    }

    private static bool TryGetPlayerVitals(out PlayerHealth health, out FirstPersonPlayerController controller)
    {
        health = null;
        controller = null;

        var player = PlayerSpawner.CurrentPlayer != null
            ? PlayerSpawner.CurrentPlayer
            : PlayerGameObject.Value;

        if (player == null)
            controller = FirstPersonPlayerController.instance;
        else
            controller = player.GetComponent<FirstPersonPlayerController>();

        if (player == null && controller != null)
            player = controller.gameObject;

        if (player != null)
            health = player.GetComponent<PlayerHealth>();

        return health != null || controller != null;
    }

    [Serializable]
    private struct State
    {
        public float health;
        public float maxHealth;
        public float stamina;
        public float maxStamina;
    }
}
