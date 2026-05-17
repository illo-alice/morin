using System;
using System.Collections;
using UnityEngine;

public sealed class PlayerTransformSaveAdapter : MonoBehaviour, ISaveable, ISaveKeyProvider, IRoutineBootable
{
    private const string SaveKeyValue = "player.transform";

    [SerializeField] private int _bootSequenceNumber = 10;
    [SerializeField] private bool _loadDuringBoot = true;

    public int BootSequenceNumber => _bootSequenceNumber;
    public string SaveKey => SaveKeyValue;

    public IEnumerator Boot(Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Loading player position"));

        if (_loadDuringBoot && SaveManager.Instance != null)
            SaveManager.Instance.TryRestore(this);

        onProgress?.Invoke(new BootProgress(1f, "Player position loaded"));
        yield return null;
    }

    public bool TryCaptureSave(out string json)
    {
        var player = GetPlayerTransform();

        if (player == null)
        {
            json = null;
            return false;
        }

        json = JsonUtility.ToJson(new State
        {
            position = player.position,
            rotation = player.rotation
        });
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        var player = GetPlayerTransform();

        if (player == null)
            return;

        var state = JsonUtility.FromJson<State>(json);
        var characterController = player.GetComponent<CharacterController>();

        if (characterController != null)
            characterController.enabled = false;

        player.SetPositionAndRotation(state.position, state.rotation);

        if (characterController != null)
            characterController.enabled = true;
    }

    public static bool TryGetSavedPosition(out Vector3 position)
    {
        position = default;

        if (!TryGetSavedTransform(out position, out _))
            return false;

        return true;
    }

    public static bool TryGetSavedTransform(out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = Quaternion.identity;

        if (SaveManager.Instance == null || !SaveManager.Instance.TryGetSaveEntryJson(SaveKeyValue, out var json))
            return false;

        var state = JsonUtility.FromJson<State>(json);
        position = state.position;
        rotation = state.rotation;
        return true;
    }

    private static Transform GetPlayerTransform()
    {
        if (PlayerSpawner.CurrentPlayer != null)
            return PlayerSpawner.CurrentPlayer.transform;

        return PlayerGameObject.Value != null ? PlayerGameObject.Value.transform : null;
    }

    [Serializable]
    private struct State
    {
        public Vector3 position;
        public Quaternion rotation;
    }
}
