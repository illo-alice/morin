using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ChunkUtil
{
    private const int CandidateYieldStep = 256;
    private const int CandidateAcceptYieldStep = 128;
    private const int PropFilterYieldStep = 64;

    private static readonly Dictionary<Vector2Int, PropData[]> PropsByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, List<PropCandidate>> PropCandidatesByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, PropData[]> TerrainPlatformPropsByChunkIdCache = new();
    private static readonly Dictionary<Vector2Int, TerrainPlatform[]> TerrainPlatformsByChunkIdCache = new();
    private static readonly HashSet<long> LoggedCandidateStableIdTieKeys = new();
    private static readonly IReadOnlyList<PropData> EmptyPropDataList = Array.Empty<PropData>();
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

    public static PropData[] GetPropsByChunkId(Vector2Int chunkId) => GetPropsByChunkId(chunkId.x, chunkId.y);
    public static PropData[] GetPropsByChunkId(Vector2Int chunkId, PropType propType) => GetPropsByChunkId(chunkId.x, chunkId.y, propType);
    
    public static PropData[] GetPropsByChunkId(int x, int y) => GetPropsByChunkId(x, y, null);

    public static PropData[] GetPropsByChunkId(int x, int y, PropType propType) => GetPropsByChunkId(x, y, (PropType?)propType);

    public static IEnumerator GetPropsByChunkIdRoutine(Vector2Int chunkId, Action<PropData[]> onComplete, Func<bool> isCanceled = null)
    {
        PropData[] props = null;
        var routine = GetPropsByChunkIdUnfilteredRoutine(chunkId, value => props = value, isCanceled);

        while (routine.MoveNext())
            yield return null;

        onComplete?.Invoke(props ?? Array.Empty<PropData>());
    }

    private static PropData[] GetPropsByChunkId(int x, int y, PropType? propTypeFilter)
    {
        var props = GetPropsByChunkIdUnfiltered(new Vector2Int(x, y));

        if (!propTypeFilter.HasValue)
            return props;

        var result = new List<PropData>();

        for (var i = 0; i < props.Length; i++)
        {
            if (props[i].PropType == propTypeFilter.Value)
                result.Add(props[i]);
        }

        return result.ToArray();
    }

    private static PropData[] GetPropsByChunkIdUnfiltered(Vector2Int targetChunkId)
    {
        if (PropsByChunkIdCache.TryGetValue(targetChunkId, out var cachedProps))
            return cachedProps;

        var propsAsset = WorldParameters.Props;

        if (propsAsset == null)
            return Array.Empty<PropData>();

        var props = propsAsset.values ?? EmptyPropDataList;
        var candidates = new List<PropCandidate>();

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            var chunkId = targetChunkId + NeighborOffsets[i];
            candidates.AddRange(GetPropCandidatesByChunkId(chunkId, props));
            AddEnergyManipulatorCandidates(candidates, chunkId, propsAsset);
        }

        candidates.Sort(CompareCandidates);

        var acceptedCandidates = new List<PropCandidate>();
        var result = new List<PropData>();

        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];

            if (IntersectsAny(candidate, acceptedCandidates))
                continue;

            acceptedCandidates.Add(candidate);

            if (candidate.chunkId == targetChunkId)
                result.Add(candidate.propData.CloneAt(candidate.position, candidate.stableId));
        }

        var resultArray = result.ToArray();
        PropsByChunkIdCache.Add(targetChunkId, resultArray);

        return resultArray;
    }

    private static IEnumerator GetPropsByChunkIdUnfilteredRoutine(Vector2Int targetChunkId, Action<PropData[]> onComplete, Func<bool> isCanceled)
    {
        if (PropsByChunkIdCache.TryGetValue(targetChunkId, out var cachedProps))
        {
            onComplete?.Invoke(cachedProps);
            yield break;
        }

        var propsAsset = WorldParameters.Props;

        if (propsAsset == null)
        {
            onComplete?.Invoke(Array.Empty<PropData>());
            yield break;
        }

        var props = propsAsset.values ?? EmptyPropDataList;
        var candidates = new List<PropCandidate>();

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var neighborChunkId = targetChunkId + NeighborOffsets[i];
            List<PropCandidate> neighborCandidates = null;
            var routine = GetPropCandidatesByChunkIdRoutine(neighborChunkId, props, value => neighborCandidates = value, isCanceled);

            while (routine.MoveNext())
                yield return null;

            if (neighborCandidates != null)
                candidates.AddRange(neighborCandidates);

            AddEnergyManipulatorCandidates(candidates, neighborChunkId, propsAsset);

            yield return null;
        }

        candidates.Sort(CompareCandidates);

        var acceptedCandidates = new List<PropCandidate>();
        var result = new List<PropData>();

        for (var i = 0; i < candidates.Count; i++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var candidate = candidates[i];

            if (!IntersectsAny(candidate, acceptedCandidates))
            {
                acceptedCandidates.Add(candidate);

                if (candidate.chunkId == targetChunkId)
                    result.Add(candidate.propData.CloneAt(candidate.position, candidate.stableId));
            }

            if (i % CandidateAcceptYieldStep == 0)
                yield return null;
        }

        var resultArray = result.ToArray();
        PropsByChunkIdCache[targetChunkId] = resultArray;
        onComplete?.Invoke(resultArray);
    }

    public static List<PropData> GetTerrainPlatformPropsByChunkId(Vector2Int chunkId)
    {
        return new List<PropData>(GetTerrainPlatformPropsByChunkIdCached(chunkId));
    }

    private static PropData[] GetTerrainPlatformPropsByChunkIdCached(Vector2Int chunkId)
    {
        if (TerrainPlatformPropsByChunkIdCache.TryGetValue(chunkId, out var cachedProps))
            return cachedProps;

        var result = new List<PropData>();
        var chunkSize = WorldParameters.ChunkSize;
        var chunkMin = new Vector2(chunkId.x * chunkSize, chunkId.y * chunkSize);
        var chunkMax = chunkMin + new Vector2(chunkSize, chunkSize);

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            var sourceChunk = chunkId + NeighborOffsets[i];

            if (!IsChunkInsideWorld(sourceChunk))
                continue;

            var props = GetPropsByChunkIdUnfiltered(sourceChunk);

            for (var propIndex = 0; propIndex < props.Length; propIndex++)
            {
                var prop = props[propIndex];

                if (prop.Radius > 0f && CircleOverlapsRect(prop.position, prop.Radius, chunkMin, chunkMax))
                    result.Add(prop);
            }
        }

        var resultArray = result.ToArray();
        TerrainPlatformPropsByChunkIdCache.Add(chunkId, resultArray);

        return resultArray;
    }

    private static IEnumerator GetTerrainPlatformPropsByChunkIdRoutine(Vector2Int chunkId, Action<PropData[]> onComplete, Func<bool> isCanceled)
    {
        if (TerrainPlatformPropsByChunkIdCache.TryGetValue(chunkId, out var cachedProps))
        {
            onComplete?.Invoke(cachedProps);
            yield break;
        }

        var result = new List<PropData>();
        var chunkSize = WorldParameters.ChunkSize;
        var chunkMin = new Vector2(chunkId.x * chunkSize, chunkId.y * chunkSize);
        var chunkMax = chunkMin + new Vector2(chunkSize, chunkSize);

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var sourceChunk = chunkId + NeighborOffsets[i];

            if (!IsChunkInsideWorld(sourceChunk))
                continue;

            PropData[] props = null;
            var routine = GetPropsByChunkIdUnfilteredRoutine(sourceChunk, value => props = value, isCanceled);

            while (routine.MoveNext())
                yield return null;

            if (props == null)
                continue;

            for (var propIndex = 0; propIndex < props.Length; propIndex++)
            {
                if (IsCanceled(isCanceled))
                    yield break;

                var prop = props[propIndex];

                if (prop.Radius > 0f && CircleOverlapsRect(prop.position, prop.Radius, chunkMin, chunkMax))
                    result.Add(prop);

                if (propIndex % PropFilterYieldStep == 0)
                    yield return null;
            }
        }

        var resultArray = result.ToArray();
        TerrainPlatformPropsByChunkIdCache[chunkId] = resultArray;
        onComplete?.Invoke(resultArray);
    }

    public static int GetChunkSeed(Vector2Int chunkId) => GetChunkSeed(chunkId.x, chunkId.y);
    
    public static int GetChunkSeed(int x, int y)
    {
        return RandomUtil.Hash(WorldParameters.Seed, x, y);
    }

    private static List<PropCandidate> GetPropCandidatesByChunkId(Vector2Int chunkId, IReadOnlyList<PropData> props)
    {
        if (PropCandidatesByChunkIdCache.TryGetValue(chunkId, out var cachedCandidates))
            return cachedCandidates;

        var result = new List<PropCandidate>();
        var x = chunkId.x;
        var y = chunkId.y;
        var chunkSeed = GetChunkSeed(x, y);
        var chunkSize = WorldParameters.ChunkSize;
        var chunkOrigin = new Vector2(x * chunkSize, y * chunkSize);

        for (var cellX = 0; cellX < chunkSize; cellX++)
        for (var cellY = 0; cellY < chunkSize; cellY++)
        for (var propIndex = 0; propIndex < props.Count; propIndex++)
        {
            var propData = props[propIndex];

            if (propData.PropType == PropType.EnergyManipulator)
                continue;

            var density = Mathf.Clamp01(propData.Density);
            var spawnRoll = RandomUtil.Value01(chunkSeed, cellX, cellY, propIndex, 0);

            if (spawnRoll > density)
                continue;

            var cellOffset = RandomUtil.InsideCell(chunkSeed, x, y, cellX, cellY, propIndex);
            var position = chunkOrigin + new Vector2(cellX + cellOffset.x, cellY + cellOffset.y);

            if (propData.BiomeType != BiomeUtil.GetBiomeByPoint(position))
                continue;

            var priority = RandomUtil.Hash(chunkSeed, cellX, cellY, propIndex, 3);

            result.Add(new PropCandidate
            {
                propData = propData,
                position = position,
                radius = propData.Radius,
                priority = priority,
                propType = propData.PropType,
                chunkId = chunkId,
                cellX = cellX,
                cellY = cellY,
                propIndex = propIndex,
                stableId = CreatePropStableId(x, y, cellX, cellY, propIndex)
            });
        }

        PropCandidatesByChunkIdCache.Add(chunkId, result);

        return result;
    }

    private static IEnumerator GetPropCandidatesByChunkIdRoutine(
        Vector2Int chunkId,
        IReadOnlyList<PropData> props,
        Action<List<PropCandidate>> onComplete,
        Func<bool> isCanceled)
    {
        if (PropCandidatesByChunkIdCache.TryGetValue(chunkId, out var cachedCandidates))
        {
            onComplete?.Invoke(cachedCandidates);
            yield break;
        }

        var result = new List<PropCandidate>();
        var x = chunkId.x;
        var y = chunkId.y;
        var chunkSeed = GetChunkSeed(x, y);
        var chunkSize = WorldParameters.ChunkSize;
        var chunkOrigin = new Vector2(x * chunkSize, y * chunkSize);
        var checksSinceYield = 0;

        for (var cellX = 0; cellX < chunkSize; cellX++)
        for (var cellY = 0; cellY < chunkSize; cellY++)
        for (var propIndex = 0; propIndex < props.Count; propIndex++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var propData = props[propIndex];

            if (propData.PropType == PropType.EnergyManipulator)
                continue;

            var density = Mathf.Clamp01(propData.Density);
            var spawnRoll = RandomUtil.Value01(chunkSeed, cellX, cellY, propIndex, 0);

            if (spawnRoll <= density)
            {
                var cellOffset = RandomUtil.InsideCell(chunkSeed, x, y, cellX, cellY, propIndex);
                var position = chunkOrigin + new Vector2(cellX + cellOffset.x, cellY + cellOffset.y);

                if (propData.BiomeType == BiomeUtil.GetBiomeByPoint(position))
                {
                    var priority = RandomUtil.Hash(chunkSeed, cellX, cellY, propIndex, 3);

                    result.Add(new PropCandidate
                    {
                        propData = propData,
                        position = position,
                        radius = propData.Radius,
                        priority = priority,
                        propType = propData.PropType,
                        chunkId = chunkId,
                        cellX = cellX,
                        cellY = cellY,
                        propIndex = propIndex,
                        stableId = CreatePropStableId(x, y, cellX, cellY, propIndex)
                    });
                }
            }

            checksSinceYield++;

            if (checksSinceYield >= CandidateYieldStep)
            {
                checksSinceYield = 0;
                yield return null;
            }
        }

        PropCandidatesByChunkIdCache[chunkId] = result;
        onComplete?.Invoke(result);
    }

    private static void AddEnergyManipulatorCandidates(List<PropCandidate> candidates, Vector2Int targetChunkId, Props propsAsset)
    {
        var config = propsAsset != null ? propsAsset.EnergyManipulator : null;

        if (candidates == null || config == null || !config.Enabled)
            return;

        var regions = GetEnergyManipulatorRegions();

        if (regions == null || regions.Count == 0)
            return;

        foreach (var pair in regions)
            AddEnergyManipulatorCandidatesForRegion(candidates, targetChunkId, pair.Value, config);
    }

    private static void AddEnergyManipulatorCandidatesForRegion(
        List<PropCandidate> candidates,
        Vector2Int targetChunkId,
        Region region,
        EnergyManipulatorPropConfig config)
    {
        if (region == null)
            return;

        var count = GetEnergyManipulatorCount(region.id, config);

        for (var i = 0; i < count; i++)
        {
            var position = GetEnergyManipulatorPosition(region, i);

            if (PointToChunkIndex(position) != targetChunkId)
                continue;

            var stableId = CreateEnergyManipulatorStableId(region.id, i);
            var propData = PropData.CreateRuntime(
                PropType.EnergyManipulator,
                region.biomeType,
                config.Prefab,
                config.Radius,
                config.Density,
                position,
                stableId
            );

            candidates.Add(new PropCandidate
            {
                propData = propData,
                position = position,
                radius = propData.Radius,
                priority = int.MaxValue - i,
                propType = propData.PropType,
                chunkId = targetChunkId,
                cellX = Mathf.FloorToInt(position.x) - targetChunkId.x * WorldParameters.ChunkSize,
                cellY = Mathf.FloorToInt(position.y) - targetChunkId.y * WorldParameters.ChunkSize,
                propIndex = 100000 + i,
                stableId = stableId
            });
        }
    }

    private static int GetEnergyManipulatorCount(int regionId, EnergyManipulatorPropConfig config)
    {
        var regionSize = WorldParameters.ChunkSize * Mathf.Max(1, WorldParameters.BiomeRegionSizeInChunks);
        var densityCount = Mathf.RoundToInt(regionSize * regionSize * config.Density);
        var min = config.MinPerRegion;
        var max = config.MaxPerRegion;
        return Mathf.Clamp(densityCount, min, max);
    }

    private static Vector2 GetEnergyManipulatorPosition(Region region, int index)
    {
        var worldSize = WorldParameters.WorldSize;
        var bounds = GetRegionBoundaryBounds(region);

        if (bounds.HasValue)
        {
            var rect = bounds.Value;

            for (var attempt = 0; attempt < 256; attempt++)
            {
                var x = RandomUtil.Range(
                    Mathf.FloorToInt(rect.xMin),
                    Mathf.CeilToInt(rect.xMax) + 1,
                    WorldParameters.Seed,
                    region.id,
                    index,
                    attempt,
                    92011
                );
                var y = RandomUtil.Range(
                    Mathf.FloorToInt(rect.yMin),
                    Mathf.CeilToInt(rect.yMax) + 1,
                    WorldParameters.Seed,
                    region.id,
                    index,
                    attempt,
                    92012
                );
                var offset = RandomUtil.InsideCell(WorldParameters.Seed, region.id, index, attempt, 92013, 0);
                var position = new Vector2(
                    Mathf.Clamp(x + offset.x, 0f, worldSize - 0.001f),
                    Mathf.Clamp(y + offset.y, 0f, worldSize - 0.001f)
                );

                if (BiomeUtil.GetRegionIdByPoint(position) == region.id)
                    return position;
            }
        }

        for (var attempt = 0; attempt < 128; attempt++)
        {
            var x = RandomUtil.Range(0, worldSize, WorldParameters.Seed, region.id, index, attempt, 92001);
            var y = RandomUtil.Range(0, worldSize, WorldParameters.Seed, region.id, index, attempt, 92002);
            var offset = RandomUtil.InsideCell(WorldParameters.Seed, region.id, index, attempt, 92003, 0);
            var position = new Vector2(
                Mathf.Clamp(x + offset.x, 0f, worldSize - 0.001f),
                Mathf.Clamp(y + offset.y, 0f, worldSize - 0.001f)
            );

            if (BiomeUtil.GetRegionIdByPoint(position) == region.id)
                return position;
        }

        return GetEnergyManipulatorFallbackPosition(region);
    }

    private static IReadOnlyDictionary<int, Region> GetEnergyManipulatorRegions()
    {
        if (EnergyRegistry.Instance != null && EnergyRegistry.Instance.regions != null && EnergyRegistry.Instance.regions.Count > 0)
            return EnergyRegistry.Instance.regions;

        if (CachedEnergyManipulatorRegions != null)
            return CachedEnergyManipulatorRegions;

        var step = Mathf.Max(1, WorldParameters.ChunkSize / 4);
        CachedEnergyManipulatorRegions = BiomeUtil.GetBiomeRegions(step);
        return CachedEnergyManipulatorRegions;
    }

    private static Rect? GetRegionBoundaryBounds(Region region)
    {
        if (region.boundaryPoints == null || region.boundaryPoints.Count == 0)
            return null;

        var minX = region.boundaryPoints[0].x;
        var maxX = minX;
        var minY = region.boundaryPoints[0].y;
        var maxY = minY;

        for (var i = 1; i < region.boundaryPoints.Count; i++)
        {
            var point = region.boundaryPoints[i];
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private static Vector2 GetEnergyManipulatorFallbackPosition(Region region)
    {
        if (region.boundaryPoints == null || region.boundaryPoints.Count == 0)
            return WorldParameters.CentralPoint;

        var startIndex = RandomUtil.Range(0, region.boundaryPoints.Count, WorldParameters.Seed, region.id, 92021);

        for (var i = 0; i < region.boundaryPoints.Count; i++)
        {
            var point = region.boundaryPoints[(startIndex + i) % region.boundaryPoints.Count];
            var position = new Vector2(
                Mathf.Clamp(point.x + 0.5f, 0f, WorldParameters.WorldSize - 0.001f),
                Mathf.Clamp(point.y + 0.5f, 0f, WorldParameters.WorldSize - 0.001f)
            );

            if (BiomeUtil.GetRegionIdByPoint(position) == region.id)
                return position;
        }

        var sum = Vector2.zero;

        for (var i = 0; i < region.boundaryPoints.Count; i++)
            sum += region.boundaryPoints[i];

        return Vector2.Min(sum / region.boundaryPoints.Count, Vector2.one * (WorldParameters.WorldSize - 0.001f));
    }

    private static int CreateEnergyManipulatorStableId(int regionId, int index)
    {
        return RandomUtil.Hash(WorldParameters.Seed, regionId, index, 93001) & int.MaxValue;
    }

    private static bool IntersectsAny(PropCandidate candidate, IReadOnlyList<PropCandidate> candidates)
    {
        for (var i = 0; i < candidates.Count; i++)
        {
            var other = candidates[i];

            if (Intersects(candidate, other))
                return true;
        }

        return false;
    }

    private static bool Intersects(PropCandidate first, PropCandidate second)
    {
        if (first.propType == PropType.EnergyManipulator && second.propType == PropType.EnergyManipulator)
            return false;

        var radius = first.radius + second.radius;
        return (first.position - second.position).sqrMagnitude <= radius * radius;
    }

    private static int CompareCandidates(PropCandidate first, PropCandidate second)
    {
        var firstTypePriority = PropTypeUtil.GetPriority(first.propType);
        var secondTypePriority = PropTypeUtil.GetPriority(second.propType);

        if (firstTypePriority != secondTypePriority)
            return secondTypePriority.CompareTo(firstTypePriority);

        if (first.priority != second.priority)
            return second.priority.CompareTo(first.priority);

        if (first.stableId != second.stableId)
            return second.stableId.CompareTo(first.stableId);

        LogStableIdTie(first, second);

        if (first.chunkId.x != second.chunkId.x)
            return first.chunkId.x.CompareTo(second.chunkId.x);

        if (first.chunkId.y != second.chunkId.y)
            return first.chunkId.y.CompareTo(second.chunkId.y);

        if (first.cellX != second.cellX)
            return first.cellX.CompareTo(second.cellX);

        if (first.cellY != second.cellY)
            return first.cellY.CompareTo(second.cellY);

        return first.propIndex.CompareTo(second.propIndex);
    }

    private static void LogStableIdTie(PropCandidate first, PropCandidate second)
    {
        if (IsSameCandidate(first, second))
            return;

        var key = GetCandidateTieLogKey(first, second);

        if (!LoggedCandidateStableIdTieKeys.Add(key))
            return;

        Debug.LogWarning(
            $"{nameof(ChunkUtil)} candidate stable id tie: " +
            $"priority={first.priority}, stableId={first.stableId}, " +
            $"first=(chunk={first.chunkId.x}:{first.chunkId.y}, cell={first.cellX}:{first.cellY}, propIndex={first.propIndex}, type={first.propType}, pos={first.position}), " +
            $"second=(chunk={second.chunkId.x}:{second.chunkId.y}, cell={second.cellX}:{second.cellY}, propIndex={second.propIndex}, type={second.propType}, pos={second.position})."
        );
    }

    private static bool IsSameCandidate(PropCandidate first, PropCandidate second)
    {
        return first.chunkId == second.chunkId &&
               first.cellX == second.cellX &&
               first.cellY == second.cellY &&
               first.propIndex == second.propIndex;
    }

    private static long GetCandidateTieLogKey(PropCandidate first, PropCandidate second)
    {
        var firstKey = GetCandidateIdentityHash(first);
        var secondKey = GetCandidateIdentityHash(second);

        if (firstKey > secondKey)
        {
            var temp = firstKey;
            firstKey = secondKey;
            secondKey = temp;
        }

        return ((long)firstKey << 32) ^ (uint)secondKey;
    }

    private static int GetCandidateIdentityHash(PropCandidate candidate)
    {
        return RandomUtil.Hash(candidate.chunkId.x, candidate.chunkId.y, candidate.cellX, candidate.cellY, candidate.propIndex);
    }

    private static int CreatePropStableId(int chunkX, int chunkY, int cellX, int cellY, int propIndex)
    {
        return RandomUtil.Hash(WorldParameters.Seed, chunkX, chunkY, cellX, cellY, propIndex, 4) & int.MaxValue;
    }

    public static Vector2Int PointToChunkIndex(Vector2 point)
    {
        var x = Mathf.FloorToInt(point.x / WorldParameters.ChunkSize);
        var y = Mathf.FloorToInt(point.y / WorldParameters.ChunkSize);
        
        return new Vector2Int(x, y);
    }

    public static float GetTerrainHeightByWorldPoint(Vector2 point)
    {
        var amplitude = 1f;
        var frequency = 1f / WorldParameters.TerrainNoiseScale;
        var noiseValue = 0f;
        var amplitudeSum = 0f;

        for (var octave = 0; octave < WorldParameters.TerrainNoiseOctaves; octave++)
        {
            var offsetX = RandomUtil.Range(-100000, 100000, WorldParameters.Seed, 1200, octave);
            var offsetY = RandomUtil.Range(-100000, 100000, WorldParameters.Seed, 1201, octave);
            var sampleX = (point.x + offsetX) * frequency;
            var sampleY = (point.y + offsetY) * frequency;

            noiseValue += Mathf.PerlinNoise(sampleX, sampleY) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= WorldParameters.TerrainNoisePersistence;
            frequency *= WorldParameters.TerrainNoiseLacunarity;
        }

        if (amplitudeSum <= 0f)
            return WorldParameters.TerrainHeightOffset;

        var normalizedNoise = noiseValue / amplitudeSum;
        return WorldParameters.TerrainHeightOffset + (normalizedNoise * 2f - 1f) * WorldParameters.TerrainHeightAmplitude;
    }

    private static float GetTerrainHeightByWorldPoint(Vector2 point, IReadOnlyList<TerrainPlatform> platforms)
    {
        if (platforms == null)
            return GetTerrainHeightByWorldPoint(point);

        for (var i = 0; i < platforms.Count; i++)
        {
            var platform = platforms[i];

            if ((point - platform.position).sqrMagnitude <= platform.radiusSqr)
                return platform.height;
        }

        return GetTerrainHeightByWorldPoint(point);
    }

    public static Mesh CreateTerrainMeshByChunkId(Vector2Int chunkId, int resolution)
    {
        var chunkSize = WorldParameters.ChunkSize;
        var origin = new Vector2(chunkId.x * chunkSize, chunkId.y * chunkSize);
        var platforms = GetTerrainPlatformsByChunkId(chunkId);

        return CreateTerrainMesh(origin, chunkSize, resolution, platforms);
    }

    public static IEnumerator CreateTerrainMeshByChunkIdRoutine(
        Vector2Int chunkId,
        int resolution,
        Action<Mesh> onComplete,
        Func<bool> isCanceled = null)
    {
        var chunkSize = WorldParameters.ChunkSize;
        var origin = new Vector2(chunkId.x * chunkSize, chunkId.y * chunkSize);
        TerrainPlatform[] platforms = null;
        var platformsRoutine = GetTerrainPlatformsByChunkIdRoutine(chunkId, value => platforms = value, isCanceled);

        while (platformsRoutine.MoveNext())
            yield return null;

        if (IsCanceled(isCanceled))
            yield break;

        var meshRoutine = CreateTerrainMeshRoutine(origin, chunkSize, resolution, platforms, onComplete, isCanceled);

        while (meshRoutine.MoveNext())
            yield return null;
    }

    public static Mesh CreateTerrainMesh(Vector2 worldOrigin, int size, int resolution)
    {
        return CreateTerrainMesh(worldOrigin, size, resolution, null);
    }

    private static Mesh CreateTerrainMesh(Vector2 worldOrigin, int size, int resolution, IReadOnlyList<TerrainPlatform> platforms)
    {
        resolution = Mathf.Max(1, resolution);

        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var trianglesByBiome = CreateTriangleLists();
        var vertexCountPerLine = resolution + 1;
        var step = size / (float)resolution;

        for (var z = 0; z <= resolution; z++)
        for (var x = 0; x <= resolution; x++)
        {
            var localPoint = new Vector2(x * step, z * step);
            var worldPoint = worldOrigin + localPoint;
            var height = GetTerrainHeightByWorldPoint(worldPoint, platforms);

            vertices.Add(new Vector3(localPoint.x, height, localPoint.y));
            uvs.Add(new Vector2(x / (float)resolution, z / (float)resolution));
        }

        for (var z = 0; z < resolution; z++)
        for (var x = 0; x < resolution; x++)
        {
            var v00 = z * vertexCountPerLine + x;
            var v10 = v00 + 1;
            var v01 = v00 + vertexCountPerLine;
            var v11 = v01 + 1;
            var biome = BiomeUtil.GetBiomeByPoint(worldOrigin + new Vector2((x + 0.5f) * step, (z + 0.5f) * step));

            AddTriangle(trianglesByBiome, biome, v00, v01, v10);
            AddTriangle(trianglesByBiome, biome, v10, v01, v11);
        }

        AddTerrainSkirts(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine);

        var mesh = new Mesh
        {
            name = $"Terrain Chunk {worldOrigin.x:0}_{worldOrigin.y:0} LOD {resolution}",
        };

        if (vertices.Count > ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = BiomeTypeEnum.Count;

        for (var i = 0; i < trianglesByBiome.Length; i++)
            mesh.SetTriangles(trianglesByBiome[i], i, true);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private static IEnumerator CreateTerrainMeshRoutine(
        Vector2 worldOrigin,
        int size,
        int resolution,
        IReadOnlyList<TerrainPlatform> platforms,
        Action<Mesh> onComplete,
        Func<bool> isCanceled)
    {
        resolution = Mathf.Max(1, resolution);

        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var trianglesByBiome = CreateTriangleLists();
        var vertexCountPerLine = resolution + 1;
        var step = size / (float)resolution;

        for (var z = 0; z <= resolution; z++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            for (var x = 0; x <= resolution; x++)
            {
                var localPoint = new Vector2(x * step, z * step);
                var worldPoint = worldOrigin + localPoint;
                var height = GetTerrainHeightByWorldPoint(worldPoint, platforms);

                vertices.Add(new Vector3(localPoint.x, height, localPoint.y));
                uvs.Add(new Vector2(x / (float)resolution, z / (float)resolution));
            }

            yield return null;
        }

        for (var z = 0; z < resolution; z++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            for (var x = 0; x < resolution; x++)
            {
                var v00 = z * vertexCountPerLine + x;
                var v10 = v00 + 1;
                var v01 = v00 + vertexCountPerLine;
                var v11 = v01 + 1;
                var biome = BiomeUtil.GetBiomeByPoint(worldOrigin + new Vector2((x + 0.5f) * step, (z + 0.5f) * step));

                AddTriangle(trianglesByBiome, biome, v00, v01, v10);
                AddTriangle(trianglesByBiome, biome, v10, v01, v11);
            }

            yield return null;
        }

        AddTerrainSkirts(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine);

        var mesh = new Mesh
        {
            name = $"Terrain Chunk {worldOrigin.x:0}_{worldOrigin.y:0} LOD {resolution}",
        };

        if (vertices.Count > ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = BiomeTypeEnum.Count;

        for (var i = 0; i < trianglesByBiome.Length; i++)
            mesh.SetTriangles(trianglesByBiome[i], i, true);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        onComplete?.Invoke(mesh);
    }

    private static TerrainPlatform[] GetTerrainPlatformsByChunkId(Vector2Int chunkId)
    {
        if (TerrainPlatformsByChunkIdCache.TryGetValue(chunkId, out var cachedPlatforms))
            return cachedPlatforms;

        var props = GetTerrainPlatformPropsByChunkIdCached(chunkId);
        var platforms = new TerrainPlatform[props.Length];

        for (var i = 0; i < props.Length; i++)
        {
            var prop = props[i];
            var radius = prop.Radius;

            platforms[i] = new TerrainPlatform
            {
                position = prop.position,
                radiusSqr = radius * radius,
                height = GetTerrainHeightByWorldPoint(prop.position),
            };
        }

        TerrainPlatformsByChunkIdCache.Add(chunkId, platforms);

        return platforms;
    }

    private static IEnumerator GetTerrainPlatformsByChunkIdRoutine(Vector2Int chunkId, Action<TerrainPlatform[]> onComplete, Func<bool> isCanceled)
    {
        if (TerrainPlatformsByChunkIdCache.TryGetValue(chunkId, out var cachedPlatforms))
        {
            onComplete?.Invoke(cachedPlatforms);
            yield break;
        }

        PropData[] props = null;
        var propsRoutine = GetTerrainPlatformPropsByChunkIdRoutine(chunkId, value => props = value, isCanceled);

        while (propsRoutine.MoveNext())
            yield return null;

        if (IsCanceled(isCanceled))
            yield break;

        if (props == null)
            props = Array.Empty<PropData>();
        var platforms = new TerrainPlatform[props.Length];

        for (var i = 0; i < props.Length; i++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var prop = props[i];
            var radius = prop.Radius;

            platforms[i] = new TerrainPlatform
            {
                position = prop.position,
                radiusSqr = radius * radius,
                height = GetTerrainHeightByWorldPoint(prop.position),
            };

            if (i % PropFilterYieldStep == 0)
                yield return null;
        }

        TerrainPlatformsByChunkIdCache[chunkId] = platforms;
        onComplete?.Invoke(platforms);
    }

    private static void TrimCache<T>(Dictionary<Vector2Int, T> cache, Vector2Int center, int maxChunkDistance)
    {
        if (cache.Count == 0)
            return;

        var keysToRemove = new List<Vector2Int>();

        foreach (var pair in cache)
        {
            if (GetChunkDistance(pair.Key, center) > maxChunkDistance)
                keysToRemove.Add(pair.Key);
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
        var closest = new Vector2(closestX, closestY);

        return (center - closest).sqrMagnitude <= radius * radius;
    }

    private static bool IsChunkInsideWorld(Vector2Int chunk)
    {
        return chunk.x >= 0 &&
               chunk.y >= 0 &&
               chunk.x < WorldParameters.WorldDimension &&
               chunk.y < WorldParameters.WorldDimension;
    }

    private static List<int>[] CreateTriangleLists()
    {
        var triangles = new List<int>[BiomeTypeEnum.Count];

        for (var i = 0; i < triangles.Length; i++)
            triangles[i] = new List<int>();

        return triangles;
    }

    private static void AddTerrainSkirts(
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int>[] trianglesByBiome,
        Vector2 worldOrigin,
        int resolution,
        int size,
        int vertexCountPerLine)
    {
        if (WorldParameters.TerrainSkirtDepth <= 0f)
            return;

        AddTerrainSkirtEdge(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine, TerrainSkirtEdge.Bottom);
        AddTerrainSkirtEdge(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine, TerrainSkirtEdge.Top);
        AddTerrainSkirtEdge(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine, TerrainSkirtEdge.Left);
        AddTerrainSkirtEdge(vertices, uvs, trianglesByBiome, worldOrigin, resolution, size, vertexCountPerLine, TerrainSkirtEdge.Right);
    }

    private static void AddTerrainSkirtEdge(
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int>[] trianglesByBiome,
        Vector2 worldOrigin,
        int resolution,
        int size,
        int vertexCountPerLine,
        TerrainSkirtEdge edge)
    {
        var frontTopIndices = new int[resolution + 1];
        var frontBottomIndices = new int[resolution + 1];
        var backTopIndices = new int[resolution + 1];
        var backBottomIndices = new int[resolution + 1];

        for (var i = 0; i <= resolution; i++)
        {
            var sourceTopIndex = GetTerrainEdgeVertexIndex(i, resolution, vertexCountPerLine, edge);
            var topVertex = vertices[sourceTopIndex];
            var bottomVertex = new Vector3(topVertex.x, topVertex.y - WorldParameters.TerrainSkirtDepth, topVertex.z);

            frontTopIndices[i] = vertices.Count;
            vertices.Add(topVertex);
            uvs.Add(uvs[sourceTopIndex]);

            frontBottomIndices[i] = vertices.Count;
            vertices.Add(bottomVertex);
            uvs.Add(uvs[sourceTopIndex]);

            backTopIndices[i] = vertices.Count;
            vertices.Add(topVertex);
            uvs.Add(uvs[sourceTopIndex]);

            backBottomIndices[i] = vertices.Count;
            vertices.Add(bottomVertex);
            uvs.Add(uvs[sourceTopIndex]);
        }

        for (var i = 0; i < resolution; i++)
        {
            var biome = BiomeUtil.GetBiomeByPoint(GetTerrainEdgeWorldPoint(worldOrigin, i + 0.5f, resolution, size, edge));

            AddTriangle(trianglesByBiome, biome, frontTopIndices[i], frontBottomIndices[i], frontTopIndices[i + 1]);
            AddTriangle(trianglesByBiome, biome, frontTopIndices[i + 1], frontBottomIndices[i], frontBottomIndices[i + 1]);

            AddTriangle(trianglesByBiome, biome, backTopIndices[i + 1], backBottomIndices[i], backTopIndices[i]);
            AddTriangle(trianglesByBiome, biome, backBottomIndices[i + 1], backBottomIndices[i], backTopIndices[i + 1]);
        }
    }

    private static int GetTerrainEdgeVertexIndex(int index, int resolution, int vertexCountPerLine, TerrainSkirtEdge edge)
    {
        switch (edge)
        {
            case TerrainSkirtEdge.Bottom:
                return index;
            case TerrainSkirtEdge.Top:
                return resolution * vertexCountPerLine + index;
            case TerrainSkirtEdge.Left:
                return index * vertexCountPerLine;
            case TerrainSkirtEdge.Right:
                return index * vertexCountPerLine + resolution;
            default:
                return index;
        }
    }

    private static Vector2 GetTerrainEdgeWorldPoint(Vector2 worldOrigin, float index, int resolution, int size, TerrainSkirtEdge edge)
    {
        var position = index / resolution * size;

        switch (edge)
        {
            case TerrainSkirtEdge.Bottom:
                return worldOrigin + new Vector2(position, 0f);
            case TerrainSkirtEdge.Top:
                return worldOrigin + new Vector2(position, size);
            case TerrainSkirtEdge.Left:
                return worldOrigin + new Vector2(0f, position);
            case TerrainSkirtEdge.Right:
                return worldOrigin + new Vector2(size, position);
            default:
                return worldOrigin;
        }
    }

    private static void AddTriangle(List<int>[] trianglesByBiome, BiomeType biome, int first, int second, int third)
    {
        var triangles = trianglesByBiome[GetBiomeSubMeshIndex(biome)];
        triangles.Add(first);
        triangles.Add(second);
        triangles.Add(third);
    }

    private static int GetBiomeSubMeshIndex(BiomeType biome)
    {
        for (var i = 0; i < BiomeTypeEnum.Values.Length; i++)
        {
            if (BiomeTypeEnum.Values[i] == biome)
                return i;
        }

        return 0;
    }

    private enum TerrainSkirtEdge
    {
        Bottom,
        Top,
        Left,
        Right,
    }
}

public struct PropCandidate
{
    public PropData propData;
    public Vector2 position;
    public float radius;
    public int priority;
    public PropType propType;
    public Vector2Int chunkId;
    public int cellX;
    public int cellY;
    public int propIndex;
    public int stableId;
}

public struct TerrainPlatform
{
    public Vector2 position;
    public float radiusSqr;
    public float height;
}

public enum PropType
{
    Building,
    EnergyManipulator = 1,
    Environment = 2,
    Furnace,
    Cage,
    Funnel,
}

public static class PropTypeUtil
{
    public static readonly PropType[] GoalStructureTypes =
    {
        PropType.Furnace,
        PropType.Cage,
        PropType.Funnel,
    };

    public static readonly PropType[] StructureTypes =
    {
        PropType.Furnace,
        PropType.Cage,
        PropType.Funnel,
        PropType.EnergyManipulator,
    };

    public static int GetPriority(PropType propType)
    {
        if (propType == PropType.EnergyManipulator)
            return 4;

        if (propType == PropType.Building)
            return 3;

        if (IsGoalStructureType(propType))
            return 2;

        return 0;
    }

    public static bool IsGoalStructureType(PropType propType)
    {
        for (var i = 0; i < GoalStructureTypes.Length; i++)
        {
            if (GoalStructureTypes[i] == propType)
                return true;
        }

        return false;
    }

    public static bool IsStructureType(PropType propType)
    {
        for (var i = 0; i < StructureTypes.Length; i++)
        {
            if (StructureTypes[i] == propType)
                return true;
        }

        return false;
    }
}
