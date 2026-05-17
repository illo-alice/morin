using System;
using System.Collections;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour, IRoutineBootable
{
    public static event Action<GameObject> PlayerSpawned;

    [SerializeField] private int _bootSequenceNumber = 8;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Vector3 _spawnOffset;
    [SerializeField] private ChunkStreamer _chunkStreamer;
    
    public int BootSequenceNumber => _bootSequenceNumber;
    public static GameObject CurrentPlayer { get; private set; }

    private GameObject Spawn()
    {
        var spawnRotation = Quaternion.identity;
        Vector3 spawnPoint;

        if (PlayerTransformSaveAdapter.TryGetSavedTransform(out var savedPosition, out var savedRotation))
        {
            spawnPoint = savedPosition;
            spawnRotation = savedRotation;
        }
        else
        {
            spawnPoint = new Vector3(
                WorldParameters.CentralPoint.x,
                ChunkUtil.GetTerrainHeightByWorldPoint(WorldParameters.CentralPoint),
                WorldParameters.CentralPoint.y
            );

            spawnPoint += _spawnOffset;
        }

        CurrentPlayer = Instantiate(_prefab, spawnPoint, spawnRotation);
        PlayerSpawned?.Invoke(CurrentPlayer);

        return CurrentPlayer;
    }
    
    public IEnumerator Boot(Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Spawning player"));
        yield return null;

        var player = Spawn();
        SetPlayerMovementBlocked(player, true);
        onProgress?.Invoke(new BootProgress(0.5f, "Player spawned"));

        if (_chunkStreamer != null)
        {
            yield return _chunkStreamer.PreparePlayerStartRoutine(player.transform,
                progress => onProgress?.Invoke(new BootProgress(0.5f + progress.Value * 0.25f, progress.Message)));
        }
        else
        {
            Debug.LogError($"{nameof(PlayerSpawner)} requires a {nameof(ChunkStreamer)} reference.", this);
        }

        SetPlayerMovementBlocked(player, false);
        onProgress?.Invoke(new BootProgress(1f, "Player spawned"));
        yield return null;
    }

    private void OnDestroy()
    {
        CurrentPlayer = null;
    }

    private static void SetPlayerMovementBlocked(GameObject player, bool blocked)
    {
        if (player == null)
            return;

        var controllers = player.GetComponentsInChildren<FirstPersonPlayerController>(true);

        for (var i = 0; i < controllers.Length; i++)
        {
            if (blocked)
                controllers[i].BlockMovement();
            else
                controllers[i].UnblockMovement();
        }
    }
}
