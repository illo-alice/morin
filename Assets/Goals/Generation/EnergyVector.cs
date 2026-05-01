using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct EnergyVector
{
    [SerializeField] private float _vibe;
    [SerializeField] private float _electric;
    [SerializeField] private float _smile;

    public float Vibe => Mathf.Max(0f, _vibe);
    public float Electric => Mathf.Max(0f, _electric);
    public float Smile => Mathf.Max(0f, _smile);

    public bool IsEmpty => Vibe <= 0f && Electric <= 0f && Smile <= 0f;

    public float Get(EnergyType energyType)
    {
        switch (energyType)
        {
            case EnergyType.Vibe:
                return Vibe;
            case EnergyType.Electric:
                return Electric;
            case EnergyType.Smile:
                return Smile;
            default:
                return 0f;
        }
    }

    public EnergyVector Multiply(float multiplier)
    {
        return new EnergyVector(
            Vibe * multiplier,
            Electric * multiplier,
            Smile * multiplier
        );
    }

    public EnergyVector Add(EnergyType energyType, float amount)
    {
        amount = Mathf.Max(0f, amount);

        switch (energyType)
        {
            case EnergyType.Vibe:
                return new EnergyVector(Vibe + amount, Electric, Smile);
            case EnergyType.Electric:
                return new EnergyVector(Vibe, Electric + amount, Smile);
            case EnergyType.Smile:
                return new EnergyVector(Vibe, Electric, Smile + amount);
            default:
                return this;
        }
    }

    public EnergyVector Subtract(EnergyType energyType, float amount)
    {
        amount = Mathf.Max(0f, amount);

        switch (energyType)
        {
            case EnergyType.Vibe:
                return new EnergyVector(Mathf.Max(0f, Vibe - amount), Electric, Smile);
            case EnergyType.Electric:
                return new EnergyVector(Vibe, Mathf.Max(0f, Electric - amount), Smile);
            case EnergyType.Smile:
                return new EnergyVector(Vibe, Electric, Mathf.Max(0f, Smile - amount));
            default:
                return this;
        }
    }

    public static EnergyVector DeterministicBetween(EnergyVector min, EnergyVector max, int stableId, int salt)
    {
        return new EnergyVector(
            DeterministicRange(min.Vibe, max.Vibe, stableId, salt, 1),
            DeterministicRange(min.Electric, max.Electric, stableId, salt, 2),
            DeterministicRange(min.Smile, max.Smile, stableId, salt, 3)
        );
    }

    private static float DeterministicRange(float first, float second, int stableId, int salt, int component)
    {
        var min = Mathf.Min(first, second);
        var max = Mathf.Max(first, second);

        if (max <= min)
            return min;

        var roll = RandomUtil.Value01(WorldParameters.Seed, stableId, salt, component);
        return min + roll * (max - min);
    }

    public EnergyVector(float vibe, float electric, float smile)
    {
        _vibe = vibe;
        _electric = electric;
        _smile = smile;
    }
}

public static class StructureEnergyCostUtil
{
    private const int FurnaceCostSalt = 801;
    private const int CageCostSalt = 901;

    public static EnergyVector GetFurnaceEnergyCostPerSpirit(int furnaceId)
    {
        return EnergyVector.DeterministicBetween(
            WorldParameters.FurnaceEnergyCostPerSpiritMin,
            WorldParameters.FurnaceEnergyCostPerSpiritMax,
            furnaceId,
            FurnaceCostSalt
        );
    }

    public static EnergyVector GetCageEnergyCostPerSpiritSecond(int cageId)
    {
        return EnergyVector.DeterministicBetween(
            WorldParameters.CageEnergyCostPerSpiritSecondMin,
            WorldParameters.CageEnergyCostPerSpiritSecondMax,
            cageId,
            CageCostSalt
        );
    }
}

public static class RegionGraphUtil
{
    private static readonly Vector2Int[] NeighborOffsets =
    {
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1),
    };

    public static Dictionary<int, List<int>> BuildRegionNeighbors()
    {
        var step = GetRegionGraphStep();
        var regions = BiomeUtil.GetBiomeRegions(step);

        return BuildRegionNeighbors(regions, step);
    }

    public static Dictionary<int, List<int>> BuildRegionNeighbors(IReadOnlyDictionary<int, Region> regions)
    {
        return BuildRegionNeighbors(regions, GetRegionGraphStep());
    }

    private static Dictionary<int, List<int>> BuildRegionNeighbors(IReadOnlyDictionary<int, Region> regions, int step)
    {
        var result = new Dictionary<int, List<int>>();
        var worldSize = WorldParameters.WorldSize;

        if (regions == null)
            return result;

        foreach (var region in regions.Values)
            result[region.id] = new List<int>();

        foreach (var region in regions.Values)
        {
            for (var i = 0; i < region.boundaryPoints.Count; i++)
            {
                var point = region.boundaryPoints[i];

                for (var offsetIndex = 0; offsetIndex < NeighborOffsets.Length; offsetIndex++)
                {
                    var neighborPoint = point + NeighborOffsets[offsetIndex] * step;

                    if (neighborPoint.x < 0 || neighborPoint.y < 0 || neighborPoint.x >= worldSize || neighborPoint.y >= worldSize)
                        continue;

                    var neighborRegionId = BiomeUtil.GetRegionIdByPoint(neighborPoint);

                    if (neighborRegionId == region.id)
                        continue;

                    AddNeighbor(result, region.id, neighborRegionId);
                    AddNeighbor(result, neighborRegionId, region.id);
                }
            }
        }

        return result;
    }

    private static int GetRegionGraphStep()
    {
        return Mathf.Max(1, WorldParameters.ChunkSize / 4);
    }

    private static void AddNeighbor(Dictionary<int, List<int>> neighborsByRegion, int regionId, int neighborRegionId)
    {
        if (!neighborsByRegion.TryGetValue(regionId, out var neighbors))
        {
            neighbors = new List<int>();
            neighborsByRegion[regionId] = neighbors;
        }

        if (!neighbors.Contains(neighborRegionId))
            neighbors.Add(neighborRegionId);
    }
}

public static class EnergyTransportUtil
{
    private const int RegionTransportSalt = 701;

    public static float GetNeighborTransportCost(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        var min = WorldParameters.RegionEnergyTransportCostMin;
        var max = WorldParameters.RegionEnergyTransportCostMax;

        if (max <= min)
            return min;

        var roll = RandomUtil.Value01(
            WorldParameters.Seed,
            sourceRegionId,
            targetRegionId,
            (int)energyType,
            RegionTransportSalt
        );

        return min + roll * (max - min);
    }

    public static Dictionary<int, float> GetCheapestPathCostsToRegion(
        IReadOnlyDictionary<int, List<int>> neighborsByRegion,
        int targetRegionId,
        EnergyType energyType)
    {
        var distances = new Dictionary<int, float>();
        var visited = new HashSet<int>();

        foreach (var regionId in neighborsByRegion.Keys)
            distances[regionId] = float.PositiveInfinity;

        if (!distances.ContainsKey(targetRegionId))
            distances[targetRegionId] = 0f;
        else
            distances[targetRegionId] = 0f;

        while (TryGetClosestUnvisited(distances, visited, out var currentRegionId))
        {
            visited.Add(currentRegionId);

            if (!neighborsByRegion.TryGetValue(currentRegionId, out var neighbors))
                continue;

            for (var i = 0; i < neighbors.Count; i++)
            {
                var neighborRegionId = neighbors[i];
                var edgeCost = GetNeighborTransportCost(neighborRegionId, currentRegionId, energyType);
                var candidateDistance = distances[currentRegionId] + edgeCost;

                if (!distances.ContainsKey(neighborRegionId) || candidateDistance < distances[neighborRegionId])
                    distances[neighborRegionId] = candidateDistance;
            }
        }

        return distances;
    }

    private static bool TryGetClosestUnvisited(
        Dictionary<int, float> distances,
        HashSet<int> visited,
        out int regionId)
    {
        regionId = 0;
        var bestDistance = float.PositiveInfinity;
        var found = false;

        foreach (var pair in distances)
        {
            if (visited.Contains(pair.Key) || pair.Value >= bestDistance)
                continue;

            regionId = pair.Key;
            bestDistance = pair.Value;
            found = true;
        }

        return found;
    }
}
