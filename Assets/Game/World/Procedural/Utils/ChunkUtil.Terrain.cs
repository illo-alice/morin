using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ChunkUtil
{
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

        ProceduralSpawnInstance[] props = null;
        var propsRoutine = GetTerrainPlatformPropsByChunkIdRoutine(chunkId, value => props = value, isCanceled);

        while (propsRoutine.MoveNext())
            yield return null;

        if (IsCanceled(isCanceled))
            yield break;

        if (props == null)
            props = Array.Empty<ProceduralSpawnInstance>();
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
