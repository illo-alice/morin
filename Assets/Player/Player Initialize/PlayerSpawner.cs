using System;
using System.Collections;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour, IProgressBootable
{
    [SerializeField] private int _bootSequenceNumber = 3;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Vector3 _spawnOffset;
    [SerializeField] private ChunkStreamer _chunkStreamer;
    
    public int BootSequenceNumber => _bootSequenceNumber;

    private void Spawn()
    {
        var spawnPoint = new Vector3(WorldParameters.CentralPoint.x, 
            ChunkUtil.GetTerrainHeightByWorldPoint(WorldParameters.CentralPoint), WorldParameters.CentralPoint.y);
        
        spawnPoint += _spawnOffset;

        var player = Instantiate(_prefab, spawnPoint, Quaternion.identity);
        
        _chunkStreamer.SetPlayer(player.transform);
    }
    
    public void Boot()
    {
        throw new Exception("Boot not implemented");
    }

    public IEnumerator BootRoutine(Action<BootProgress> onProgress)
    {
        onProgress(new BootProgress(0f, "Spawning player"));
        yield return null;
        Spawn();
        onProgress(new BootProgress(1f, "Player spawned"));
        yield return null;
    }
}
