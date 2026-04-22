using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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

    public static Mesh CreateTerrainMeshByChunkId(Vector2Int chunkId, int resolution)
    {
        var chunkSize = WorldParameters.ChunkSize;
        var origin = new Vector2(chunkId.x * chunkSize, chunkId.y * chunkSize);

        return CreateTerrainMesh(origin, chunkSize, resolution);
    }

    public static Mesh CreateTerrainMesh(Vector2 worldOrigin, int size, int resolution)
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
            var height = GetTerrainHeightByWorldPoint(worldPoint);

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
        var bottomIndices = new int[resolution + 1];

        for (var i = 0; i <= resolution; i++)
        {
            var sourceTopIndex = GetTerrainEdgeVertexIndex(i, resolution, vertexCountPerLine, edge);
            var topVertex = vertices[sourceTopIndex];
            var bottomVertex = new Vector3(topVertex.x, topVertex.y - WorldParameters.TerrainSkirtDepth, topVertex.z);

            bottomIndices[i] = vertices.Count;
            vertices.Add(topVertex);
            uvs.Add(uvs[sourceTopIndex]);

            bottomIndices[i] = vertices.Count;
            vertices.Add(bottomVertex);
            uvs.Add(uvs[sourceTopIndex]);
        }

        for (var i = 0; i < resolution; i++)
        {
            var skirtTopA = bottomIndices[i] - 1;
            var skirtBottomA = bottomIndices[i];
            var skirtTopB = bottomIndices[i + 1] - 1;
            var skirtBottomB = bottomIndices[i + 1];
            var biome = BiomeUtil.GetBiomeByPoint(GetTerrainEdgeWorldPoint(worldOrigin, i + 0.5f, resolution, size, edge));

            AddTriangle(trianglesByBiome, biome, skirtTopA, skirtBottomA, skirtTopB);
            AddTriangle(trianglesByBiome, biome, skirtTopB, skirtBottomA, skirtBottomB);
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
