using System;
using System.Collections.Generic;
using UnityEngine;

public class ChunkUtil
{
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

    public static PropData[] GetPropsByChunkId(Vector2Int chunkId) => GetPropsByChunkId(chunkId.x, chunkId.y);
    public static PropData[] GetPropsByChunkId(Vector2Int chunkId, PropType propType) => GetPropsByChunkId(chunkId.x, chunkId.y, propType);
    
    public static PropData[] GetPropsByChunkId(int x, int y) => GetPropsByChunkId(x, y, null);

    public static PropData[] GetPropsByChunkId(int x, int y, PropType propType) => GetPropsByChunkId(x, y, (PropType?)propType);

    private static PropData[] GetPropsByChunkId(int x, int y, PropType? propTypeFilter)
    {
        var propsAsset = WorldParameters.Props;

        if (propsAsset == null || propsAsset.values == null)
            return Array.Empty<PropData>();

        var props = propsAsset.values;
        var targetChunkId = new Vector2Int(x, y);
        var candidates = new List<PropCandidate>();

        for (var i = 0; i < NeighborOffsets.Length; i++)
        {
            var chunkId = targetChunkId + NeighborOffsets[i];
            candidates.AddRange(GetPropCandidatesByChunkId(chunkId.x, chunkId.y, props));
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

            if (candidate.chunkId == targetChunkId && (!propTypeFilter.HasValue || candidate.propType == propTypeFilter.Value))
                result.Add(candidate.propData.CloneAt(candidate.position, candidate.stableId));
        }

        return result.ToArray();
    }

    public static int GetChunkSeed(Vector2Int chunkId) => GetChunkSeed(chunkId.x, chunkId.y);
    
    public static int GetChunkSeed(int x, int y)
    {
        return RandomUtil.Hash(WorldParameters.Seed, x, y);
    }

    private static List<PropCandidate> GetPropCandidatesByChunkId(int x, int y, IReadOnlyList<PropData> props)
    {
        var result = new List<PropCandidate>();
        var chunkSeed = GetChunkSeed(x, y);
        var chunkSize = WorldParameters.ChunkSize;
        var chunkOrigin = new Vector2(x * chunkSize, y * chunkSize);
        var chunkId = new Vector2Int(x, y);

        for (var cellX = 0; cellX < chunkSize; cellX++)
        for (var cellY = 0; cellY < chunkSize; cellY++)
        for (var propIndex = 0; propIndex < props.Count; propIndex++)
        {
            var propData = props[propIndex];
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
                stableId = RandomUtil.Hash(chunkSeed, cellX, cellY, propIndex, 4)
            });
        }

        return result;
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

        return second.stableId.CompareTo(first.stableId);
    }

    public static Vector2Int PointToChunkIndex(Vector2 point)
    {
        var x = Mathf.FloorToInt(point.x / WorldParameters.ChunkSize);
        var y = Mathf.FloorToInt(point.y / WorldParameters.ChunkSize);
        
        return new Vector2Int(x, y);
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
    public int stableId;
}

public enum PropType
{
    Building,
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

    public static int GetPriority(PropType propType)
    {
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
}
