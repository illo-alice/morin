using System;
using System.Collections.Generic;
using UnityEngine;

public static class BiomeUtil
{
    private const float ClipEpsilon = 0.0001f;

    public static BiomeType GetBiomeByPoint(Vector2 point)
    {
        return GetBiomeSiteByPoint(point).biomeType;
    }

    public static int GetRegionIdByPoint(Vector2 point)
    {
        return GetBiomeSiteByPoint(point).id;
    }

    public static Dictionary<int, Region> GetBiomeRegions()
    {
        return GetBiomeRegions(1);
    }

    public static int GetVisibleBiomeRegionCount()
    {
        return GetVisibleBiomeRegionIds().Count;
    }

    public static Dictionary<int, Region> GetBiomeRegions(int step)
    {
        var regions = new Dictionary<int, Region>();
        var worldSize = WorldParameters.WorldSize;
        step = Mathf.Max(1, step);

        for (var x = 0; x < worldSize; x += step)
        for (var y = 0; y < worldSize; y += step)
        {
            var point = new Vector2(x, y);
            var site = GetBiomeSiteByPoint(point);

            if (!regions.ContainsKey(site.id))
                regions.Add(site.id, new Region(site.id, site.biomeType));

            if (IsRegionBoundaryPoint(x, y, site.id, worldSize, step))
                regions[site.id].boundaryPoints.Add(new Vector2Int(x, y));
        }

        return regions;
    }

    private static HashSet<int> GetVisibleBiomeRegionIds()
    {
        var sites = GetCandidateBiomeSitesForWorld();
        var result = new HashSet<int>();
        var worldSize = WorldParameters.WorldSize;

        for (var i = 0; i < sites.Count; i++)
        {
            if (DoesVoronoiCellOverlapWorld(sites[i], sites, worldSize))
                result.Add(sites[i].id);
        }

        return result;
    }

    private static bool IsRegionBoundaryPoint(int x, int y, int regionId, int worldSize, int step)
    {
        if (x == 0 || y == 0 || x + step >= worldSize || y + step >= worldSize)
            return true;

        return GetRegionIdByPoint(new Vector2(x - step, y)) != regionId ||
               GetRegionIdByPoint(new Vector2(x + step, y)) != regionId ||
               GetRegionIdByPoint(new Vector2(x, y - step)) != regionId ||
               GetRegionIdByPoint(new Vector2(x, y + step)) != regionId;
    }

    private static BiomeSite GetBiomeSiteByPoint(Vector2 point)
    {
        var cellSize = GetRegionSize();
        var cellX = Mathf.FloorToInt(point.x / cellSize);
        var cellY = Mathf.FloorToInt(point.y / cellSize);
        var searchRadius = Mathf.Max(1, WorldParameters.BiomeVoronoiSearchRadius);
        var bestSite = default(BiomeSite);
        var bestDistance = float.MaxValue;

        for (var x = cellX - searchRadius; x <= cellX + searchRadius; x++)
        for (var y = cellY - searchRadius; y <= cellY + searchRadius; y++)
        {
            var site = GetBiomeSite(x, y, cellSize);
            var distance = (site.position - point).sqrMagnitude;

            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            bestSite = site;
        }

        return bestSite;
    }

    private static List<BiomeSite> GetCandidateBiomeSitesForWorld()
    {
        var result = new List<BiomeSite>();
        var cellSize = GetRegionSize();
        var searchRadius = Mathf.Max(1, WorldParameters.BiomeVoronoiSearchRadius);
        var worldSize = WorldParameters.WorldSize;
        var minCell = Mathf.FloorToInt(0f / cellSize) - searchRadius;
        var maxCell = Mathf.FloorToInt(worldSize / (float)cellSize) + searchRadius;

        for (var x = minCell; x <= maxCell; x++)
        for (var y = minCell; y <= maxCell; y++)
            result.Add(GetBiomeSite(x, y, cellSize));

        return result;
    }

    private static bool DoesVoronoiCellOverlapWorld(BiomeSite site, IReadOnlyList<BiomeSite> sites, int worldSize)
    {
        var polygon = new List<Vector2>
        {
            new(0f, 0f),
            new(worldSize, 0f),
            new(worldSize, worldSize),
            new(0f, worldSize),
        };

        for (var i = 0; i < sites.Count; i++)
        {
            var other = sites[i];

            if (other.id == site.id)
                continue;

            ClipPolygonToCloserSite(polygon, site, other);

            if (polygon.Count == 0)
                return false;
        }

        return polygon.Count > 0;
    }

    private static void ClipPolygonToCloserSite(List<Vector2> polygon, BiomeSite site, BiomeSite other)
    {
        if (polygon.Count == 0)
            return;

        var input = new List<Vector2>(polygon);
        polygon.Clear();

        for (var i = 0; i < input.Count; i++)
        {
            var current = input[i];
            var next = input[(i + 1) % input.Count];
            var currentInside = IsCloserToSite(current, site, other);
            var nextInside = IsCloserToSite(next, site, other);

            if (currentInside && nextInside)
            {
                polygon.Add(next);
            }
            else if (currentInside && !nextInside)
            {
                polygon.Add(GetBisectorIntersection(current, next, site, other));
            }
            else if (!currentInside && nextInside)
            {
                polygon.Add(GetBisectorIntersection(current, next, site, other));
                polygon.Add(next);
            }
        }
    }

    private static bool IsCloserToSite(Vector2 point, BiomeSite site, BiomeSite other)
    {
        return (point - site.position).sqrMagnitude <= (point - other.position).sqrMagnitude + ClipEpsilon;
    }

    private static Vector2 GetBisectorIntersection(Vector2 from, Vector2 to, BiomeSite site, BiomeSite other)
    {
        var direction = to - from;
        var normal = other.position - site.position;
        var limit = (other.position.sqrMagnitude - site.position.sqrMagnitude) * 0.5f;
        var denominator = Vector2.Dot(normal, direction);

        if (Mathf.Abs(denominator) <= Mathf.Epsilon)
            return from;

        var t = (limit - Vector2.Dot(normal, from)) / denominator;
        return from + direction * Mathf.Clamp01(t);
    }

    private static BiomeSite GetBiomeSite(int cellX, int cellY, float cellSize)
    {
        var offsetX = RandomUtil.Value01(WorldParameters.Seed, cellX, cellY, 10);
        var offsetY = RandomUtil.Value01(WorldParameters.Seed, cellX, cellY, 11);
        var id = RandomUtil.Hash(WorldParameters.Seed, cellX, cellY, 12) & 0x7fffffff;

        return new BiomeSite
        {
            id = id,
            biomeType = GetBiomeTypeByCell(cellX, cellY),
            position = new Vector2((cellX + offsetX) * cellSize, (cellY + offsetY) * cellSize)
        };
    }

    private static BiomeType GetBiomeTypeByCell(int cellX, int cellY)
    {
        var biomes = (BiomeType[])Enum.GetValues(typeof(BiomeType));
        var seedOffset = RandomUtil.Hash(WorldParameters.Seed, 13);
        var biomeIndex = PositiveModulo(cellX + cellY * 2 + seedOffset, biomes.Length);

        return biomes[biomeIndex];
    }

    private static int GetRegionSize()
    {
        return Mathf.Max(1, WorldParameters.ChunkSize * Mathf.Max(1, WorldParameters.BiomeRegionSizeInChunks));
    }

    private static int PositiveModulo(int value, int divider)
    {
        var result = value % divider;
        return result < 0 ? result + divider : result;
    }

    private struct BiomeSite
    {
        public int id;
        public BiomeType biomeType;
        public Vector2 position;
    }
}

public class Region
{
    public readonly int id;
    public readonly BiomeType biomeType;
    public readonly List<Vector2Int> boundaryPoints;

    public Region(int id, BiomeType biomeType)
    {
        this.id = id;
        this.biomeType = biomeType;
        boundaryPoints = new List<Vector2Int>();
    }
}
