using System.Collections.Generic;
using UnityEngine;

public sealed class ChunkData
{
    private readonly Dictionary<int, Mesh> _meshesByResolution = new();

    public readonly Vector2Int index;
    public readonly GameObject gameObject;
    public readonly MeshFilter meshFilter;
    public readonly MeshRenderer meshRenderer;
    public readonly MeshCollider meshCollider;

    public int currentResolution = -1;

    public ChunkData(Vector2Int index, Transform parent)
    {
        this.index = index;

        var chunkSize = WorldParameters.ChunkSize;
        gameObject = new GameObject($"Chunk {index.x}:{index.y}");
        gameObject.transform.SetParent(parent, false);
        gameObject.transform.position = new Vector3(index.x * chunkSize, 0f, index.y * chunkSize);

        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshCollider = gameObject.AddComponent<MeshCollider>();
    }

    public Mesh GetOrCreateMesh(int resolution)
    {
        resolution = Mathf.Max(1, resolution);

        if (!_meshesByResolution.TryGetValue(resolution, out var mesh))
        {
            mesh = ChunkUtil.CreateTerrainMeshByChunkId(index, resolution);
            _meshesByResolution.Add(resolution, mesh);
        }

        return mesh;
    }

    public void Destroy()
    {
        foreach (var mesh in _meshesByResolution.Values)
            Object.Destroy(mesh);

        Object.Destroy(gameObject);
    }
}
