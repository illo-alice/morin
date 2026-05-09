using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static partial class ChunkUtil
{
    private const int CandidateYieldStep = 256;
    private const int CandidateAcceptYieldStep = 128;
    private const int PropFilterYieldStep = 64;

    private static readonly Dictionary<Vector2Int, ProceduralSpawnInstance[]> PropsByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, List<PropCandidate>> PropCandidatesByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, ProceduralSpawnInstance[]> TerrainPlatformPropsByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, TerrainPlatform[]> TerrainPlatformsByChunkIdCache = new();
    private static readonly HashSet<long> LoggedCandidateStableIdTieKeys = new();
    private static readonly IReadOnlyList<ProceduralSpawnInstance> EmptyPropDataList = Array.Empty<ProceduralSpawnInstance>();
    private static Dictionary<int, Region> CachedEnergyManipulatorRegions;

    private static readonly Vector2Int[] NeighborOffsets =
    {
        new Vector2Int(-1, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(-1, 1),
        new Vector2Int(0, -1),
        new Vector2Int(0, 0),
        new Vector2Int(0, 1),
        new Vector2Int(1, -1),
        new Vector2Int(1, 0),
        new Vector2Int(1, 1),
    };

    public static void ClearCaches()
    {
        PropsByChunkIdCache.Clear();
        PropCandidatesByChunkIdCache.Clear();
        TerrainPlatformPropsByChunkIdCache.Clear();
        TerrainPlatformsByChunkIdCache.Clear();
        LoggedCandidateStableIdTieKeys.Clear();
        CachedEnergyManipulatorRegions = null;
    }

    public static void TrimCachesAround(Vector2Int center, int maxChunkDistance)
    {
        maxChunkDistance = Mathf.Max(0, maxChunkDistance);

        TrimCache(PropsByChunkIdCache, center, maxChunkDistance);
        TrimCache(PropCandidatesByChunkIdCache, center, maxChunkDistance);
        TrimCache(TerrainPlatformPropsByChunkIdCache, center, maxChunkDistance);
        TrimCache(TerrainPlatformsByChunkIdCache, center, maxChunkDistance);
    }

    public static int GetChunkSeed(Vector2Int chunkId) => GetChunkSeed(chunkId.x, chunkId.y);

    public static int GetChunkSeed(int x, int y)
    {
        return RandomUtil.Hash(WorldParameters.Seed, x, y);
    }

    public static Vector2Int PointToChunkIndex(Vector2 point)
    {
        var chunkSize = WorldParameters.ChunkSize;
        return new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt(point.x / chunkSize), 0, WorldParameters.WorldDimension - 1),
            Mathf.Clamp(Mathf.FloorToInt(point.y / chunkSize), 0, WorldParameters.WorldDimension - 1)
        );
    }

    private static void TrimCache<T>(Dictionary<Vector2Int, T> cache, Vector2Int center, int maxChunkDistance)
    {
        if (cache == null || cache.Count == 0)
            return;

        var keysToRemove = new List<Vector2Int>();

        foreach (var key in cache.Keys)
        {
            if (GetChunkDistance(key, center) > maxChunkDistance)
                keysToRemove.Add(key);
        }

        for (var i = 0; i < keysToRemove.Count; i++)
            cache.Remove(keysToRemove[i]);
    }

    private static int GetChunkDistance(Vector2Int first, Vector2Int second)
    {
        return Mathf.Max(
            Mathf.Abs(first.x - second.x),
            Mathf.Abs(first.y - second.y)
        );
    }

    private static bool IsCanceled(Func<bool> isCanceled)
    {
        return isCanceled != null && isCanceled();
    }

    private static bool CircleOverlapsRect(Vector2 center, float radius, Vector2 rectMin, Vector2 rectMax)
    {
        var closestX = Mathf.Clamp(center.x, rectMin.x, rectMax.x);
        var closestY = Mathf.Clamp(center.y, rectMin.y, rectMax.y);
        var dx = center.x - closestX;
        var dy = center.y - closestY;
        return dx * dx + dy * dy <= radius * radius;
    }

    private static bool IsChunkInsideWorld(Vector2Int chunk)
    {
        return chunk.x >= 0 &&
               chunk.y >= 0 &&
               chunk.x < WorldParameters.WorldDimension &&
               chunk.y < WorldParameters.WorldDimension;
    }
}

public struct PropCandidate
{
    public ProceduralSpawnInstance spawnData;
    public Vector2 position;
    public float radius;
    public int priority;
    public int tieBreaker;
    public string typeId;
    public BiomeType biomeType;
    public Vector2Int chunkId;
    public int cellX;
    public int cellY;
    public int propIndex;
    public int contentHash;
    public int stableId;
}

public struct TerrainPlatform
{
    public Vector2 position;
    public float radiusSqr;
    public float height;
}
