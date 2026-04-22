using System.Collections.Generic;
using UnityEngine;

public class ChunkStreamer : MonoBehaviour
{
    [SerializeField] private Transform _player;
    [SerializeField] private Material[] _biomeMaterials;
    [SerializeField] private bool _useMeshColliders = true;

    private readonly Dictionary<Vector2Int, ChunkData> _chunks = new();
    private Vector2Int _currentChunk = new(-1, -1);

    public void Update()
    {
        if (_player == null || !WorldParameters.IsInitialized)
            return;

        var playerPoint = new Vector2(_player.position.x, _player.position.z);
        var chunkId = ChunkUtil.PointToChunkIndex(playerPoint);

        if (chunkId == _currentChunk)
            return;

        _currentChunk = chunkId;
        UpdateChunks();
    }

    private void UpdateChunks()
    {
        var requiredChunks = GetRequiredChunks(_currentChunk, PlayerPrefs.ViewDistance);
        var chunksToUnload = new List<Vector2Int>();

        foreach (var chunk in _chunks.Keys)
        {
            if (!requiredChunks.Contains(chunk))
                chunksToUnload.Add(chunk);
        }

        for (var i = 0; i < chunksToUnload.Count; i++)
            UnloadChunk(chunksToUnload[i]);

        foreach (var chunk in requiredChunks)
            StreamOrUpdateChunk(chunk);
    }

    private HashSet<Vector2Int> GetRequiredChunks(Vector2Int center, int viewDistance)
    {
        var result = new HashSet<Vector2Int>();
        viewDistance = Mathf.Max(0, viewDistance);

        for (var x = center.x - viewDistance; x <= center.x + viewDistance; x++)
        for (var y = center.y - viewDistance; y <= center.y + viewDistance; y++)
        {
            var chunk = new Vector2Int(x, y);

            if (IsChunkInsideWorld(chunk))
                result.Add(chunk);
        }

        return result;
    }

    private void StreamOrUpdateChunk(Vector2Int index)
    {
        if (!_chunks.TryGetValue(index, out var chunkData))
        {
            chunkData = new ChunkData(index, transform);
            chunkData.meshRenderer.sharedMaterials = GetBiomeMaterials();
            _chunks.Add(index, chunkData);
        }

        ApplyChunkLod(chunkData);
    }

    private void ApplyChunkLod(ChunkData chunkData)
    {
        var resolution = GetResolutionForChunk(chunkData.index);

        if (chunkData.currentResolution == resolution)
            return;

        var mesh = chunkData.GetOrCreateMesh(resolution);
        chunkData.currentResolution = resolution;
        chunkData.meshFilter.sharedMesh = mesh;

        if (_useMeshColliders)
            chunkData.meshCollider.sharedMesh = mesh;
        else
            chunkData.meshCollider.sharedMesh = null;
    }

    private void UnloadChunk(Vector2Int chunk)
    {
        if (!_chunks.Remove(chunk, out var chunkData))
            return;

        chunkData.Destroy();
    }

    private int GetResolutionForChunk(Vector2Int chunk)
    {
        var distance = Mathf.Max(
            Mathf.Abs(chunk.x - _currentChunk.x),
            Mathf.Abs(chunk.y - _currentChunk.y)
        );

        return PlayerPrefs.GetTerrainLodResolution(distance);
    }

    private Material[] GetBiomeMaterials()
    {
        var materials = new Material[BiomeTypeEnum.Count];

        for (var i = 0; i < materials.Length; i++)
        {
            if (_biomeMaterials != null && i < _biomeMaterials.Length)
                materials[i] = _biomeMaterials[i];
        }

        return materials;
    }

    private bool IsChunkInsideWorld(Vector2Int chunk)
    {
        return chunk.x >= 0 &&
               chunk.y >= 0 &&
               chunk.x < WorldParameters.WorldDimension &&
               chunk.y < WorldParameters.WorldDimension;
    }
}
