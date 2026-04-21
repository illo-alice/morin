using System;
using System.Collections.Generic;
using UnityEngine;

public static class BiomeUtil
{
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
