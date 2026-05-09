using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static partial class ChunkUtil
{
    public static ProceduralSpawnInstance[] GetPropsByChunkId(Vector2Int chunkId) => GetPropsByChunkId(chunkId.x, chunkId.y);
    
    public static ProceduralSpawnInstance[] GetPropsByChunkId(int x, int y) => GetPropsByChunkIdUnfiltered(new Vector2Int(x, y));

    public static IEnumerator GetPropsByChunkIdRoutine(Vector2Int chunkId, Action<ProceduralSpawnInstance[]> onComplete, Func<bool> isCanceled = null)
    {
        ProceduralSpawnInstance[] props = null;
        var routine = GetPropsByChunkIdUnfilteredRoutine(chunkId, value => props = value, isCanceled);

        while (routine.MoveNext())
            yield return null;

        onComplete?.Invoke(props ?? Array.Empty<ProceduralSpawnInstance>());
    }

    private static ProceduralSpawnInstance[] GetPropsByChunkIdUnfiltered(Vector2Int targetChunkId)
    {
        if (PropsByChunkIdCache.TryGetValue(targetChunkId, out var cachedProps))
            return cachedProps;

        var props = GetCMSSpawnProps();
        var candidates = new List<PropCandidate>();

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            var chunkId = targetChunkId + NeighborOffsets[i];
            candidates.AddRange(GetPropCandidatesByChunkId(chunkId, props));
            AddRegionSpawnCandidates(candidates, chunkId, props);
        }

        candidates.Sort(CompareCandidates);

        var acceptedCandidates = new List<PropCandidate>();
        var result = new List<ProceduralSpawnInstance>();

        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];

            if (IntersectsAny(candidate, acceptedCandidates))
                continue;

            acceptedCandidates.Add(candidate);

            if (candidate.chunkId == targetChunkId)
                result.Add(candidate.spawnData.CloneAt(candidate.position, candidate.stableId, candidate.biomeType));
        }

        var resultArray = result.ToArray();
        PropsByChunkIdCache.Add(targetChunkId, resultArray);

        return resultArray;
    }

    private static IEnumerator GetPropsByChunkIdUnfilteredRoutine(Vector2Int targetChunkId, Action<ProceduralSpawnInstance[]> onComplete, Func<bool> isCanceled)
    {
        if (PropsByChunkIdCache.TryGetValue(targetChunkId, out var cachedProps))
        {
            onComplete?.Invoke(cachedProps);
            yield break;
        }

        var props = GetCMSSpawnProps();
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

            AddRegionSpawnCandidates(candidates, neighborChunkId, props);

            yield return null;
        }

        candidates.Sort(CompareCandidates);

        var acceptedCandidates = new List<PropCandidate>();
        var result = new List<ProceduralSpawnInstance>();

        for (var i = 0; i < candidates.Count; i++)
        {
            if (IsCanceled(isCanceled))
                yield break;

            var candidate = candidates[i];

            if (!IntersectsAny(candidate, acceptedCandidates))
            {
                acceptedCandidates.Add(candidate);

                if (candidate.chunkId == targetChunkId)
                    result.Add(candidate.spawnData.CloneAt(candidate.position, candidate.stableId, candidate.biomeType));
            }

            if (i % CandidateAcceptYieldStep == 0)
                yield return null;
        }

        var resultArray = result.ToArray();
        PropsByChunkIdCache[targetChunkId] = resultArray;
        onComplete?.Invoke(resultArray);
    }

    public static List<ProceduralSpawnInstance> GetTerrainPlatformPropsByChunkId(Vector2Int chunkId)
    {
        return new List<ProceduralSpawnInstance>(GetTerrainPlatformPropsByChunkIdCached(chunkId));
    }

    private static ProceduralSpawnInstance[] GetTerrainPlatformPropsByChunkIdCached(Vector2Int chunkId)
    {
        if (TerrainPlatformPropsByChunkIdCache.TryGetValue(chunkId, out var cachedProps))
            return cachedProps;

        var result = new List<ProceduralSpawnInstance>();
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

    private static IEnumerator GetTerrainPlatformPropsByChunkIdRoutine(Vector2Int chunkId, Action<ProceduralSpawnInstance[]> onComplete, Func<bool> isCanceled)
    {
        if (TerrainPlatformPropsByChunkIdCache.TryGetValue(chunkId, out var cachedProps))
        {
            onComplete?.Invoke(cachedProps);
            yield break;
        }

        var result = new List<ProceduralSpawnInstance>();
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

            ProceduralSpawnInstance[] props = null;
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
    private static List<PropCandidate> GetPropCandidatesByChunkId(Vector2Int chunkId, IReadOnlyList<ProceduralSpawnInstance> props)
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
            var spawnData = props[propIndex];

            if (spawnData.Spawn != null && spawnData.Spawn.SpawnPerBiomeRegion)
                continue;

            var contentHash = GetSpawnContentHash(spawnData);
            var density = Mathf.Clamp01(spawnData.Density);
            var spawnRoll = RandomUtil.Value01(chunkSeed, cellX, cellY, contentHash, 0);

            if (spawnRoll > density)
                continue;

            var cellOffset = RandomUtil.InsideCell(chunkSeed, x, y, cellX, cellY, contentHash);
            var position = chunkOrigin + new Vector2(cellX + cellOffset.x, cellY + cellOffset.y);

            var biomeType = BiomeUtil.GetBiomeByPoint(position);

            if (!spawnData.AllowsBiome(biomeType))
                continue;

            var priority = RandomUtil.Hash(chunkSeed, cellX, cellY, contentHash, 3);

            result.Add(new PropCandidate
            {
                spawnData = spawnData,
                position = position,
                radius = spawnData.Radius,
                priority = spawnData.SpawnPriority,
                tieBreaker = priority,
                typeId = spawnData.TypeId,
                biomeType = biomeType,
                chunkId = chunkId,
                cellX = cellX,
                cellY = cellY,
                propIndex = propIndex,
                contentHash = contentHash,
                stableId = CreatePropStableId(x, y, cellX, cellY, contentHash)
            });
        }

        PropCandidatesByChunkIdCache.Add(chunkId, result);

        return result;
    }

    private static IEnumerator GetPropCandidatesByChunkIdRoutine(
        Vector2Int chunkId,
        IReadOnlyList<ProceduralSpawnInstance> props,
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

            var spawnData = props[propIndex];

            if (spawnData.Spawn != null && spawnData.Spawn.SpawnPerBiomeRegion)
                continue;

            var contentHash = GetSpawnContentHash(spawnData);
            var density = Mathf.Clamp01(spawnData.Density);
            var spawnRoll = RandomUtil.Value01(chunkSeed, cellX, cellY, contentHash, 0);

            if (spawnRoll <= density)
            {
                var cellOffset = RandomUtil.InsideCell(chunkSeed, x, y, cellX, cellY, contentHash);
                var position = chunkOrigin + new Vector2(cellX + cellOffset.x, cellY + cellOffset.y);

                var biomeType = BiomeUtil.GetBiomeByPoint(position);

                if (spawnData.AllowsBiome(biomeType))
                {
                    var priority = RandomUtil.Hash(chunkSeed, cellX, cellY, contentHash, 3);

                    result.Add(new PropCandidate
                    {
                        spawnData = spawnData,
                        position = position,
                        radius = spawnData.Radius,
                        priority = spawnData.SpawnPriority,
                        tieBreaker = priority,
                        typeId = spawnData.TypeId,
                        biomeType = biomeType,
                        chunkId = chunkId,
                        cellX = cellX,
                        cellY = cellY,
                        propIndex = propIndex,
                        contentHash = contentHash,
                        stableId = CreatePropStableId(x, y, cellX, cellY, contentHash)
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

    private static IReadOnlyList<ProceduralSpawnInstance> GetCMSSpawnProps()
    {
        var content = CMS.GetAllWith<ProceduralSpawnFeature>();

        if (content == null || content.Count == 0)
            return EmptyPropDataList;

        var result = new List<ProceduralSpawnInstance>();

        for (var i = 0; i < content.Count; i++)
        {
            var item = content[i];

            if (item == null || !item.TryGet<ProceduralSpawnFeature>(out var spawn) || !spawn.SpawnInProceduralWorld)
                continue;

            var spawnData = ProceduralSpawnInstance.CreateRuntime(item, spawn, default, 0);

            if (spawnData != null)
                result.Add(spawnData);
        }

        return result;
    }

    private static void AddRegionSpawnCandidates(List<PropCandidate> candidates, Vector2Int targetChunkId, IReadOnlyList<ProceduralSpawnInstance> props)
    {
        if (candidates == null || props == null || props.Count == 0)
            return;

        var regions = GetEnergyManipulatorRegions();

        if (regions == null || regions.Count == 0)
            return;

        for (var i = 0; i < props.Count; i++)
        {
            var prop = props[i];

            if (prop?.Spawn == null || !prop.Spawn.SpawnPerBiomeRegion)
                continue;

            foreach (var pair in regions)
                AddRegionSpawnCandidatesForRegion(candidates, targetChunkId, pair.Value, prop, i);
        }
    }

    private static void AddRegionSpawnCandidatesForRegion(
        List<PropCandidate> candidates,
        Vector2Int targetChunkId,
        Region region,
        ProceduralSpawnInstance source,
        int propIndex)
    {
        if (region == null)
            return;

        if (!source.AllowsBiome(region.biomeType))
            return;

        var count = GetRegionSpawnCount(region.id, source.Spawn);

        for (var i = 0; i < count; i++)
        {
            var position = GetRegionSpawnPosition(region, source.ContentId, i);

            if (PointToChunkIndex(position) != targetChunkId)
                continue;

            var stableId = CreateRegionSpawnStableId(region.id, source.ContentId, i);
            var spawnData = ProceduralSpawnInstance.CreateRuntime(
                source.Content,
                source.Spawn,
                position,
                stableId,
                region.biomeType
            );

            if (spawnData == null)
                continue;

            candidates.Add(new PropCandidate
            {
                spawnData = spawnData,
                position = position,
                radius = spawnData.Radius,
                priority = spawnData.SpawnPriority,
                tieBreaker = int.MaxValue - i,
                typeId = spawnData.TypeId,
                biomeType = region.biomeType,
                chunkId = targetChunkId,
                cellX = Mathf.FloorToInt(position.x) - targetChunkId.x * WorldParameters.ChunkSize,
                cellY = Mathf.FloorToInt(position.y) - targetChunkId.y * WorldParameters.ChunkSize,
                propIndex = 100000 + propIndex * 1000 + i,
                contentHash = RandomUtil.HashString(source.ContentId),
                stableId = stableId
            });
        }
    }

    private static int GetRegionSpawnCount(int regionId, ProceduralSpawnFeature spawn)
    {
        var regionSize = WorldParameters.ChunkSize * Mathf.Max(1, WorldParameters.BiomeRegionSizeInChunks);
        var densityCount = Mathf.RoundToInt(regionSize * regionSize * spawn.Density);
        var min = spawn.MinPerRegion;
        var max = spawn.MaxPerRegion;
        return Mathf.Clamp(densityCount, min, max);
    }

    private static Vector2 GetRegionSpawnPosition(Region region, string contentId, int index)
    {
        var worldSize = WorldParameters.WorldSize;
        var bounds = GetRegionBoundaryBounds(region);
        var contentHash = RandomUtil.HashString(contentId);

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
                    contentHash,
                    index,
                    attempt,
                    92011
                );
                var y = RandomUtil.Range(
                    Mathf.FloorToInt(rect.yMin),
                    Mathf.CeilToInt(rect.yMax) + 1,
                    WorldParameters.Seed,
                    region.id,
                    contentHash,
                    index,
                    attempt,
                    92012
                );
                var offset = RandomUtil.InsideCell(WorldParameters.Seed, region.id, contentHash, index, attempt, 92013);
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
            var x = RandomUtil.Range(0, worldSize, WorldParameters.Seed, region.id, contentHash, index, attempt, 92001);
            var y = RandomUtil.Range(0, worldSize, WorldParameters.Seed, region.id, contentHash, index, attempt, 92002);
            var offset = RandomUtil.InsideCell(WorldParameters.Seed, region.id, contentHash, index, attempt, 92003);
            var position = new Vector2(
                Mathf.Clamp(x + offset.x, 0f, worldSize - 0.001f),
                Mathf.Clamp(y + offset.y, 0f, worldSize - 0.001f)
            );

            if (BiomeUtil.GetRegionIdByPoint(position) == region.id)
                return position;
        }

        return GetRegionSpawnFallbackPosition(region, contentHash);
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

    private static Vector2 GetRegionSpawnFallbackPosition(Region region, int contentHash)
    {
        if (region.boundaryPoints == null || region.boundaryPoints.Count == 0)
            return WorldParameters.CentralPoint;

        var startIndex = RandomUtil.Range(0, region.boundaryPoints.Count, WorldParameters.Seed, region.id, contentHash, 92021);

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

    private static int CreateRegionSpawnStableId(int regionId, string contentId, int index)
    {
        return RandomUtil.Hash(WorldParameters.Seed, regionId, RandomUtil.HashString(contentId), index, 93001) & int.MaxValue;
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
        if (first.typeId == StructureTypeIds.EnergyManipulator && second.typeId == StructureTypeIds.EnergyManipulator)
            return false;

        var radius = first.radius + second.radius;
        return (first.position - second.position).sqrMagnitude <= radius * radius;
    }

    private static int CompareCandidates(PropCandidate first, PropCandidate second)
    {
        var firstTypePriority = first.priority;
        var secondTypePriority = second.priority;

        if (firstTypePriority != secondTypePriority)
            return secondTypePriority.CompareTo(firstTypePriority);

        if (first.tieBreaker != second.tieBreaker)
            return second.tieBreaker.CompareTo(first.tieBreaker);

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
            $"first=(chunk={first.chunkId.x}:{first.chunkId.y}, cell={first.cellX}:{first.cellY}, propIndex={first.propIndex}, contentHash={first.contentHash}, type={first.typeId}, pos={first.position}), " +
            $"second=(chunk={second.chunkId.x}:{second.chunkId.y}, cell={second.cellX}:{second.cellY}, propIndex={second.propIndex}, contentHash={second.contentHash}, type={second.typeId}, pos={second.position})."
        );
    }

    private static bool IsSameCandidate(PropCandidate first, PropCandidate second)
    {
        return first.chunkId == second.chunkId &&
               first.cellX == second.cellX &&
               first.cellY == second.cellY &&
               first.contentHash == second.contentHash;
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
        return RandomUtil.Hash(candidate.chunkId.x, candidate.chunkId.y, candidate.cellX, candidate.cellY, candidate.contentHash);
    }

    private static int CreatePropStableId(int chunkX, int chunkY, int cellX, int cellY, int contentHash)
    {
        return RandomUtil.Hash(WorldParameters.Seed, chunkX, chunkY, cellX, cellY, contentHash, 4) & int.MaxValue;
    }

    private static int GetSpawnContentHash(ProceduralSpawnInstance spawnData)
    {
        return RandomUtil.HashString(spawnData?.ContentId ?? string.Empty);
    }
}
