using System.Collections.Generic;
using UnityEngine;

public class ChunkStreamingBarrier : MonoBehaviour
{
    private enum Edge
    {
        Left,
        Right,
        Down,
        Up
    }

    [SerializeField, Min(1f)] private float _height = 80f;
    [SerializeField, Min(0.05f)] private float _thickness = 2f;
    [SerializeField, Min(0f)] private float _inset = 2f;
    [SerializeField] private string _playerLayerName = "Player";
    [SerializeField] private string _barrierLayerName = "StreamingBarrier";

    private readonly List<BoxCollider> _walls = new();

    private int BarrierLayer
    {
        get
        {
            var layer = LayerMask.NameToLayer(_barrierLayerName);
            return layer >= 0 ? layer : gameObject.layer;
        }
    }

    private void Awake()
    {
        ConfigureLayerCollisions();
    }

    public void Refresh(IReadOnlyDictionary<Vector2Int, ChunkData> chunks)
    {
        if (chunks == null || chunks.Count == 0 || !WorldParameters.IsInitialized)
        {
            DisableFrom(0);
            Physics.SyncTransforms();
            return;
        }

        var wallIndex = 0;

        foreach (var pair in chunks)
        {
            if (!IsChunkReady(pair.Value))
                continue;

            var chunk = pair.Key;

            if (!IsReady(chunks, chunk + Vector2Int.left))
                EnableWall(wallIndex++, chunk, Edge.Left);

            if (!IsReady(chunks, chunk + Vector2Int.right))
                EnableWall(wallIndex++, chunk, Edge.Right);

            if (!IsReady(chunks, chunk + Vector2Int.down))
                EnableWall(wallIndex++, chunk, Edge.Down);

            if (!IsReady(chunks, chunk + Vector2Int.up))
                EnableWall(wallIndex++, chunk, Edge.Up);
        }

        DisableFrom(wallIndex);
        Physics.SyncTransforms();
    }

    public void ProtectChunk(Vector2Int chunk)
    {
        if (!WorldParameters.IsInitialized)
            return;

        EnableWall(0, chunk, Edge.Left);
        EnableWall(1, chunk, Edge.Right);
        EnableWall(2, chunk, Edge.Down);
        EnableWall(3, chunk, Edge.Up);
        DisableFrom(4);
        Physics.SyncTransforms();
    }

    private void ConfigureLayerCollisions()
    {
        var playerLayer = LayerMask.NameToLayer(_playerLayerName);
        var barrierLayer = LayerMask.NameToLayer(_barrierLayerName);

        if (barrierLayer < 0)
            return;

        gameObject.layer = barrierLayer;

        for (var layer = 0; layer < 32; layer++)
            Physics.IgnoreLayerCollision(barrierLayer, layer, layer != playerLayer);
    }

    private static bool IsReady(IReadOnlyDictionary<Vector2Int, ChunkData> chunks, Vector2Int chunk)
    {
        return chunks.TryGetValue(chunk, out var data) && IsChunkReady(data);
    }

    private static bool IsChunkReady(ChunkData data)
    {
        return data != null && data.meshCollider != null && data.meshCollider.sharedMesh != null;
    }

    private void EnableWall(int index, Vector2Int chunk, Edge edge)
    {
        var wall = GetOrCreateWall(index);
        var chunkSize = WorldParameters.ChunkSize;
        var originX = chunk.x * chunkSize;
        var originZ = chunk.y * chunkSize;
        var halfHeight = _height * 0.5f;
        var layer = BarrierLayer;

        wall.gameObject.layer = layer;
        wall.gameObject.SetActive(true);

        switch (edge)
        {
            case Edge.Left:
                wall.transform.position = new Vector3(originX + _inset, halfHeight, originZ + chunkSize * 0.5f);
                wall.size = new Vector3(_thickness, _height, chunkSize);
                break;
            case Edge.Right:
                wall.transform.position = new Vector3(originX + chunkSize - _inset, halfHeight, originZ + chunkSize * 0.5f);
                wall.size = new Vector3(_thickness, _height, chunkSize);
                break;
            case Edge.Down:
                wall.transform.position = new Vector3(originX + chunkSize * 0.5f, halfHeight, originZ + _inset);
                wall.size = new Vector3(chunkSize, _height, _thickness);
                break;
            case Edge.Up:
                wall.transform.position = new Vector3(originX + chunkSize * 0.5f, halfHeight, originZ + chunkSize - _inset);
                wall.size = new Vector3(chunkSize, _height, _thickness);
                break;
        }
    }

    private BoxCollider GetOrCreateWall(int index)
    {
        while (_walls.Count <= index)
        {
            var wallObject = new GameObject($"Streaming Barrier Wall {_walls.Count}");
            wallObject.transform.SetParent(transform, false);
            wallObject.layer = BarrierLayer;

            var collider = wallObject.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            _walls.Add(collider);
        }

        return _walls[index];
    }

    private void DisableFrom(int startIndex)
    {
        for (var i = startIndex; i < _walls.Count; i++)
            _walls[i].gameObject.SetActive(false);
    }
}
