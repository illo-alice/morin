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
    public readonly Transform propsRoot;
    public readonly Transform worldObjectsRoot;

    public int currentResolution = -1;
    public bool propsSpawned;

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

        var propsObject = new GameObject("Props");
        propsObject.transform.SetParent(gameObject.transform, false);
        propsRoot = propsObject.transform;

        var worldObjectsObject = new GameObject("World Objects");
        worldObjectsObject.transform.SetParent(gameObject.transform, false);
        worldObjectsRoot = worldObjectsObject.transform;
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

    public bool TryGetMesh(int resolution, out Mesh mesh)
    {
        return _meshesByResolution.TryGetValue(Mathf.Max(1, resolution), out mesh);
    }

    public void StoreMesh(int resolution, Mesh mesh)
    {
        resolution = Mathf.Max(1, resolution);

        if (mesh == null || _meshesByResolution.ContainsKey(resolution))
            return;

        _meshesByResolution.Add(resolution, mesh);
    }

    public void Destroy()
    {
        PersistentWorldObjectUtility.UnregisterLoadedChunkRoot(index, worldObjectsRoot);
        ProceduralPropDeltaUtility.SaveAllUnder(propsRoot);

        foreach (var mesh in _meshesByResolution.Values)
            Object.Destroy(mesh);

        Object.Destroy(gameObject);
    }
}
