using System;
using UnityEngine;

public class ChunkStreamer : MonoBehaviour
{
    [SerializeField]
    private Transform _player;

    public void Update()
    {
        var position = _player.position;

        var chunkId = ChunkUtil.PointToChunkIndex(position);
        
        
    }
}
