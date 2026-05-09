using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public struct EnergyVector
{
    private const int Scale = 100;

    [SerializeField, Min(0)] private int _vibeCents;
    [SerializeField, Min(0)] private int _electricCents;
    [SerializeField, Min(0)] private int _smileCents;

    public decimal Vibe => ToDecimal(_vibeCents);
    public decimal Electric => ToDecimal(_electricCents);
    public decimal Smile => ToDecimal(_smileCents);

    public bool IsEmpty => _vibeCents <= 0 && _electricCents <= 0 && _smileCents <= 0;

    public decimal Get(EnergyType energyType)
    {
        return ToDecimal(GetCents(energyType));
    }

    public int GetCents(EnergyType energyType)
    {
        switch (energyType)
        {
            case EnergyType.Vibe:
                return Mathf.Max(0, _vibeCents);
            case EnergyType.Electric:
                return Mathf.Max(0, _electricCents);
            case EnergyType.Smile:
                return Mathf.Max(0, _smileCents);
            default:
                return 0;
        }
    }

    public EnergyVector Multiply(float multiplier)
    {
        return Multiply(FloatToDecimal(multiplier));
    }

    public EnergyVector Multiply(decimal multiplier)
    {
        multiplier = Math.Max(0m, multiplier);

        return FromCents(
            MultiplyCents(_vibeCents, multiplier),
            MultiplyCents(_electricCents, multiplier),
            MultiplyCents(_smileCents, multiplier)
        );
    }

    public EnergyVector AddCents(EnergyType energyType, int cents)
    {
        cents = Mathf.Max(0, cents);

        switch (energyType)
        {
            case EnergyType.Vibe:
                return FromCents(_vibeCents + cents, _electricCents, _smileCents);
            case EnergyType.Electric:
                return FromCents(_vibeCents, _electricCents + cents, _smileCents);
            case EnergyType.Smile:
                return FromCents(_vibeCents, _electricCents, _smileCents + cents);
            default:
                return this;
        }
    }

    public EnergyVector SubtractCents(EnergyType energyType, int cents)
    {
        cents = Mathf.Max(0, cents);

        switch (energyType)
        {
            case EnergyType.Vibe:
                return FromCents(Mathf.Max(0, _vibeCents - cents), _electricCents, _smileCents);
            case EnergyType.Electric:
                return FromCents(_vibeCents, Mathf.Max(0, _electricCents - cents), _smileCents);
            case EnergyType.Smile:
                return FromCents(_vibeCents, _electricCents, Mathf.Max(0, _smileCents - cents));
            default:
                return this;
        }
    }
    
    public bool HasAtLeastCents(EnergyType energyType, int cents)
    {
        return GetCents(energyType) >= Mathf.Max(0, cents);
    }

    public static EnergyVector DeterministicBetween(EnergyVector min, EnergyVector max, int stableId, int salt)
    {
        return FromCents(
            DeterministicRangeCents(min._vibeCents, max._vibeCents, stableId, salt, 1),
            DeterministicRangeCents(min._electricCents, max._electricCents, stableId, salt, 2),
            DeterministicRangeCents(min._smileCents, max._smileCents, stableId, salt, 3)
        );
    }

    private static int DeterministicRangeCents(int first, int second, int stableId, int salt, int component)
    {
        var min = Mathf.Min(first, second);
        var max = Mathf.Max(first, second);

        if (max <= min)
            return min;

        return RandomUtil.Range(min, max + 1, WorldParameters.Seed, stableId, salt, component);
    }

    public EnergyVector(decimal vibe, decimal electric, decimal smile)
    {
        _vibeCents = ToCents(vibe);
        _electricCents = ToCents(electric);
        _smileCents = ToCents(smile);
    }

    private EnergyVector(int vibeCents, int electricCents, int smileCents)
    {
        _vibeCents = Mathf.Max(0, vibeCents);
        _electricCents = Mathf.Max(0, electricCents);
        _smileCents = Mathf.Max(0, smileCents);
    }

    public static EnergyVector FromCents(int vibeCents, int electricCents, int smileCents)
    {
        return new EnergyVector(vibeCents, electricCents, smileCents);
    }

    public static int ToCents(decimal amount)
    {
        if (amount <= 0m)
            return 0;

        return (int)decimal.Truncate(amount * Scale);
    }

    public static decimal ToDecimal(int cents)
    {
        return Mathf.Max(0, cents) / 100m;
    }

    public static string Format(decimal amount)
    {
        return FormatCents(ToCents(amount));
    }

    public static string FormatCents(int cents)
    {
        return (Mathf.Max(0, cents) / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    }

    public static bool TryParseCents(string text, out int cents)
    {
        cents = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var currentCultureValue))
        {
            var normalized = text.Replace(',', '.');

            if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out currentCultureValue))
                return false;
        }

        cents = ToCents(currentCultureValue);
        return true;
    }

    public static decimal FloatToDecimal(float value)
    {
        if (value <= 0f || float.IsNaN(value) || float.IsInfinity(value))
            return 0m;

        return (decimal)value;
    }

    private static int MultiplyCents(int cents, decimal multiplier)
    {
        if (cents <= 0 || multiplier <= 0m)
            return 0;

        return (int)decimal.Truncate(cents * multiplier);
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

    public static int GetNeighborTransportCostCents(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        var minCents = WorldParameters.RegionEnergyTransportCostMinCents;
        var maxCents = WorldParameters.RegionEnergyTransportCostMaxCents;

        if (maxCents <= minCents)
            return minCents;

        return RandomUtil.Range(
            minCents,
            maxCents + 1,
            WorldParameters.Seed,
            sourceRegionId,
            targetRegionId,
            (int)energyType,
            RegionTransportSalt
        );
    }

    public static Dictionary<int, int> GetCheapestPathCostCentsToRegion(
        IReadOnlyDictionary<int, List<int>> neighborsByRegion,
        int targetRegionId,
        EnergyType energyType)
    {
        var distances = new Dictionary<int, int>();
        var visited = new HashSet<int>();

        foreach (var regionId in neighborsByRegion.Keys)
            distances[regionId] = int.MaxValue;

        if (!distances.ContainsKey(targetRegionId))
            distances[targetRegionId] = 0;
        else
            distances[targetRegionId] = 0;

        while (TryGetClosestUnvisited(distances, visited, out var currentRegionId))
        {
            visited.Add(currentRegionId);

            if (!neighborsByRegion.TryGetValue(currentRegionId, out var neighbors))
                continue;

            for (var i = 0; i < neighbors.Count; i++)
            {
                var neighborRegionId = neighbors[i];
                var edgeCost = GetNeighborTransportCostCents(neighborRegionId, currentRegionId, energyType);
                var candidateDistance = distances[currentRegionId] == int.MaxValue
                    ? int.MaxValue
                    : (int)Math.Min(int.MaxValue, (long)distances[currentRegionId] + edgeCost);

                if (!distances.ContainsKey(neighborRegionId) || candidateDistance < distances[neighborRegionId])
                    distances[neighborRegionId] = candidateDistance;
            }
        }

        return distances;
    }

    private static bool TryGetClosestUnvisited(
        Dictionary<int, int> distances,
        HashSet<int> visited,
        out int regionId)
    {
        regionId = 0;
        var bestDistance = int.MaxValue;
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
