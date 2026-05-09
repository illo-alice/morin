using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;

[Serializable]
public class GoalGenerationBiomeExclusion
{
    [SerializeField] private bool _excludePurpleBuildings;
    [SerializeField] private bool _excludeYellowBuildings;
    [SerializeField] private bool _excludeRedBuildings;

    public bool ExcludePurpleBuildings => _excludePurpleBuildings;
    public bool ExcludeYellowBuildings => _excludeYellowBuildings;
    public bool ExcludeRedBuildings => _excludeRedBuildings;
    public bool HasAnyExclusion => _excludePurpleBuildings || _excludeYellowBuildings || _excludeRedBuildings;

    public bool IsExcluded(BiomeType biomeType)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                return _excludePurpleBuildings;
            case BiomeType.Yellow:
                return _excludeYellowBuildings;
            case BiomeType.Red:
                return _excludeRedBuildings;
            default:
                return false;
        }
    }

    public void SetExcluded(BiomeType biomeType, bool excluded)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                _excludePurpleBuildings = excluded;
                break;
            case BiomeType.Yellow:
                _excludeYellowBuildings = excluded;
                break;
            case BiomeType.Red:
                _excludeRedBuildings = excluded;
                break;
        }
    }
}

public class GoalGenerationContext
{
    private readonly Dictionary<SpiritType, int> _availableSpiritsByType = new();
    private readonly Dictionary<EnergyType, int> _availableEnergyByType = new();
    private readonly Dictionary<int, Dictionary<EnergyType, int>> _regionEnergyByType = new();
    private readonly Dictionary<Type, List<int>> _structureRegionsByFeature = new();
    private readonly Dictionary<Type, List<StructureData>> _structuresByFeature = new();
    private readonly Dictionary<Type, Dictionary<int, StructureData>> _structuresByFeatureAndId = new();
    private readonly Dictionary<int, List<int>> _regionNeighborsByRegion;
    private readonly Dictionary<PathCostCacheKey, Dictionary<int, int>> _pathCostCache = new();

    private int _randomIndex;

    public IReadOnlyDictionary<SpiritType, int> AvailableSpiritsByType => _availableSpiritsByType;
    public IReadOnlyDictionary<EnergyType, int> AvailableEnergyByType => _availableEnergyByType;

    public int TotalAvailableSpirits => _availableSpiritsByType.Values.Sum();
    public decimal TotalAvailableEnergy => EnergyVector.ToDecimal(_availableEnergyByType.Values.Sum());

    private GoalGenerationContext(PreGeneratorData data)
    {
        _regionNeighborsByRegion = data?.Get<RegionPreGenerationData>()?.neighborsByRegion
                                   ?? RegionGraphUtil.BuildRegionNeighbors();
    }

    public static GoalGenerationContext FromPreGeneratorData(PreGeneratorData data)
    {
        return FromPreGeneratorData(data, null);
    }

    public static GoalGenerationContext FromPreGeneratorData(PreGeneratorData data, GoalGenerationBiomeExclusion biomeExclusion)
    {
        var context = new GoalGenerationContext(data);
        var buildings = data?.Get<List<BuildingData>>();

        foreach (var spiritType in SpiritTypeEnum.Values)
            context._availableSpiritsByType[spiritType] = 0;

        foreach (var energyType in EnergyTypeEnum.Values)
            context._availableEnergyByType[energyType] = 0;

        foreach (var featureType in GetGoalStructureFeatureTypes())
        {
            context._structureRegionsByFeature[featureType] = new List<int>();
            context._structuresByFeature[featureType] = new List<StructureData>();
        }

        if (buildings == null)
            return context.WithStructures(data);

        for (var i = 0; i < buildings.Count; i++)
        {
            var building = buildings[i];

            if (building == null)
                continue;

            if (biomeExclusion != null && biomeExclusion.IsExcluded(building.biomeType))
                continue;

            context._availableSpiritsByType[building.spiritType]++;
            context._availableEnergyByType[building.baseEnergyType] += building.energyCount * 100;
            context.AddRegionEnergyCents(building.biomeRegionId, building.baseEnergyType, building.energyCount * 100);
        }

        return context.WithStructures(data);
    }

    public bool HasSpirits(int amount, SpiritType spiritType)
    {
        if (amount <= 0)
            return true;

        return _availableSpiritsByType[spiritType] >= amount;
    }

    public bool HasAnySpirits(int amount)
    {
        return amount <= 0 || TotalAvailableSpirits >= amount;
    }

    public bool HasEnergy(decimal amount, EnergyType energyType)
    {
        if (amount <= 0m)
            return true;

        return _availableEnergyByType[energyType] >= EnergyVector.ToCents(amount);
    }

    public bool HasAnyEnergy(decimal amount)
    {
        return amount <= 0m || _availableEnergyByType.Values.Sum() >= EnergyVector.ToCents(amount);
    }

    public bool CanBurnSpirits(int amount, SpiritType? spiritType, int? furnaceId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return CanPayInStructureRegion<FurnaceFeature>(
            furnaceId,
            amount,
            structure => StructureGoalCostResolver.GetCostPerUnit<FurnaceFeature>(structure)
        );
    }

    public bool TryReserveBurnSpirits(int amount, SpiritType? spiritType, int? furnaceId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return TryReserveInStructure<FurnaceFeature>(
            furnaceId,
            amount,
            structure => StructureGoalCostResolver.GetCostPerUnit<FurnaceFeature>(structure)
        );
    }

    public bool CanHoldSpirits(int amount, float holdTime, SpiritType? spiritType, int? cageId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return CanPayInStructureRegion<CageFeature>(
            cageId,
            amount * EnergyVector.FloatToDecimal(holdTime),
            structure => StructureGoalCostResolver.GetCostPerUnit<CageFeature>(structure)
        );
    }

    public bool TryReserveHoldSpirits(int amount, float holdTime, SpiritType? spiritType, int? cageId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return TryReserveInStructure<CageFeature>(
            cageId,
            amount * EnergyVector.FloatToDecimal(holdTime),
            structure => StructureGoalCostResolver.GetCostPerUnit<CageFeature>(structure)
        );
    }

    public bool CanDeliverEnergy(decimal amount, EnergyType? energyType, int? funnelId)
    {
        return CanDeliverEnergyToStructure(amount, energyType, funnelId);
    }

    public bool TryReserveDeliverEnergy(decimal amount, EnergyType? energyType, int? funnelId)
    {
        return TryReserveDeliverEnergyToStructure(amount, energyType, funnelId);
    }

    public int Range(int minInclusive, int maxExclusive, int salt)
    {
        return RandomUtil.Range(
            minInclusive,
            maxExclusive,
            WorldParameters.Seed,
            salt,
            _randomIndex++
        );
    }

    public float Range(float minInclusive, float maxInclusive, int salt)
    {
        if (maxInclusive <= minInclusive)
            return minInclusive;

        return minInclusive + Value01(salt) * (maxInclusive - minInclusive);
    }

    public float Value01(int salt)
    {
        return RandomUtil.Value01(
            WorldParameters.Seed,
            salt,
            _randomIndex++
        );
    }

    public List<int> GetAvailableStructureIds<TFeature>() where TFeature : class, ICMSFeature
    {
        var result = new List<int>();
        var featureType = typeof(TFeature);

        if (!_structuresByFeature.TryGetValue(featureType, out var structures))
            return result;

        for (var i = 0; i < structures.Count; i++)
            result.Add(structures[i].stableId);

        return result;
    }

    private GoalGenerationContext WithStructures(PreGeneratorData data)
    {
        var structures = data?.Get<List<StructureData>>();

        if (structures == null)
            return this;

        for (var i = 0; i < structures.Count; i++)
        {
            var structure = structures[i];

            if (structure == null || structure.content == null)
                continue;

            AddStructureByFeature<FurnaceFeature>(structure);
            AddStructureByFeature<CageFeature>(structure);
            AddStructureByFeature<FunnelFeature>(structure);
        }

        return this;
    }

    private void AddStructureByFeature<TFeature>(StructureData structure) where TFeature : class, ICMSFeature
    {
        var featureType = typeof(TFeature);

        if (!_structuresByFeature.ContainsKey(featureType) || !structure.content.Has<TFeature>())
            return;

        _structureRegionsByFeature[featureType].Add(structure.biomeRegionId);
        _structuresByFeature[featureType].Add(structure);

        if (!_structuresByFeatureAndId.TryGetValue(featureType, out var structuresById))
        {
            structuresById = new Dictionary<int, StructureData>();
            _structuresByFeatureAndId[featureType] = structuresById;
        }

        if (structuresById.TryGetValue(structure.stableId, out var existing))
        {
            Debug.LogWarning(
                $"{nameof(GoalGenerationContext)} duplicate stable id for {featureType.Name}: " +
                $"id={structure.stableId}, first={existing.content?.Id}, second={structure.content?.Id}. " +
                "Specific goals will keep the first structure for determinism."
            );
            return;
        }

        structuresById.Add(structure.stableId, structure);
    }

    private void AddRegionEnergyCents(int regionId, EnergyType energyType, int cents)
    {
        if (!_regionEnergyByType.TryGetValue(regionId, out var energyByType))
        {
            energyByType = new Dictionary<EnergyType, int>();
            _regionEnergyByType[regionId] = energyByType;

            foreach (var type in EnergyTypeEnum.Values)
                energyByType[type] = 0;
        }

        energyByType[energyType] += Mathf.Max(0, cents);
    }

    private bool HasGoalSpirits(int amount, SpiritType? spiritType)
    {
        return spiritType.HasValue
            ? HasSpirits(amount, spiritType.Value)
            : HasAnySpirits(amount);
    }

    private bool CanPayInStructureRegion<TFeature>(
        int? structureId,
        decimal multiplier,
        System.Func<StructureData, EnergyVector> getCost) where TFeature : class, ICMSFeature
    {
        if (structureId.HasValue)
            return TryGetStructure<TFeature>(structureId.Value, out var structure) &&
                   CanPayInStructure(structure, multiplier, getCost);

        if (!_structuresByFeature.TryGetValue(typeof(TFeature), out var structures))
            return false;

        for (var i = 0; i < structures.Count; i++)
        {
            if (CanPayInStructure(structures[i], multiplier, getCost))
                return true;
        }

        return false;
    }

    private bool CanPayInStructure(
        StructureData structure,
        decimal multiplier,
        System.Func<StructureData, EnergyVector> getCost)
    {
        var cost = getCost(structure).Multiply(multiplier);

        return cost.IsEmpty || CanPayInRegion(structure.biomeRegionId, cost);
    }

    private bool TryReserveInStructure<TFeature>(
        int? structureId,
        decimal multiplier,
        System.Func<StructureData, EnergyVector> getCost) where TFeature : class, ICMSFeature
    {
        if (structureId.HasValue)
            return TryGetStructure<TFeature>(structureId.Value, out var structure) &&
                   TryReserveForStructure(structure, multiplier, getCost);

        if (!_structuresByFeature.TryGetValue(typeof(TFeature), out var structures))
            return false;

        for (var i = 0; i < structures.Count; i++)
        {
            if (TryReserveForStructure(structures[i], multiplier, getCost))
                return true;
        }

        return false;
    }

    private bool TryReserveForStructure(StructureData structure, decimal multiplier, System.Func<StructureData, EnergyVector> getCost)
    {
        var cost = getCost(structure).Multiply(multiplier);

        return cost.IsEmpty || TryReserveInRegion(structure.biomeRegionId, cost);
    }

    private bool CanDeliverEnergyToStructure(decimal amount, EnergyType? energyType, int? funnelId)
    {
        if (funnelId.HasValue)
            return TryGetStructureRegion<FunnelFeature>(funnelId.Value, out var regionId) &&
                   CanDeliverEnergyToRegion(amount, energyType, regionId);

        if (!_structureRegionsByFeature.TryGetValue(typeof(FunnelFeature), out var funnelRegions))
            return false;

        for (var i = 0; i < funnelRegions.Count; i++)
        {
            if (CanDeliverEnergyToRegion(amount, energyType, funnelRegions[i]))
                return true;
        }

        return false;
    }

    private bool TryReserveDeliverEnergyToStructure(decimal amount, EnergyType? energyType, int? funnelId)
    {
        if (funnelId.HasValue)
            return TryGetStructureRegion<FunnelFeature>(funnelId.Value, out var regionId) &&
                   TryReserveDeliverEnergyToRegion(amount, energyType, regionId);

        if (!_structureRegionsByFeature.TryGetValue(typeof(FunnelFeature), out var funnelRegions))
            return false;

        for (var i = 0; i < funnelRegions.Count; i++)
        {
            if (TryReserveDeliverEnergyToRegion(amount, energyType, funnelRegions[i]))
                return true;
        }

        return false;
    }

    private bool CanDeliverEnergyToRegion(decimal amount, EnergyType? energyType, int regionId)
    {
        return energyType.HasValue
            ? CanReserveEnergy(regionId, energyType.Value, amount)
            : CanReserveAnyEnergy(regionId, amount);
    }

    private bool TryReserveDeliverEnergyToRegion(decimal amount, EnergyType? energyType, int regionId)
    {
        return energyType.HasValue
            ? TryReserveEnergy(regionId, energyType.Value, amount)
            : TryReserveAnyEnergy(regionId, amount);
    }

    private bool TryGetStructureRegion<TFeature>(int structureId, out int regionId) where TFeature : class, ICMSFeature
    {
        regionId = 0;

        if (!TryGetStructure<TFeature>(structureId, out var structure))
            return false;

        regionId = structure.biomeRegionId;
        return true;
    }

    private bool TryGetStructure<TFeature>(int structureId, out StructureData structure) where TFeature : class, ICMSFeature
    {
        structure = null;

        if (!_structuresByFeatureAndId.TryGetValue(typeof(TFeature), out var structuresById) ||
            !structuresById.TryGetValue(structureId, out structure))
        {
            return false;
        }

        return true;
    }

    private static Type[] GetGoalStructureFeatureTypes()
    {
        return new[]
        {
            typeof(FurnaceFeature),
            typeof(CageFeature),
            typeof(FunnelFeature),
        };
    }

    private bool CanPayInRegion(int targetRegionId, EnergyVector cost)
    {
        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var required = cost.GetCents(energyType);

            if (required <= 0)
                continue;

            if (!CanReserveEnergyCents(targetRegionId, energyType, required))
                return false;
        }

        return true;
    }

    private bool TryReserveInRegion(int targetRegionId, EnergyVector cost)
    {
        var reservationPlan = new List<EnergyReservation>();

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var required = cost.GetCents(energyType);

            if (required <= 0)
                continue;

            if (!TryCreateReservationPlanCents(targetRegionId, energyType, required, reservationPlan))
                return false;
        }

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool CanReserveEnergy(int targetRegionId, EnergyType energyType, decimal amount)
    {
        return CanReserveEnergyCents(targetRegionId, energyType, EnergyVector.ToCents(amount));
    }

    private bool TryReserveEnergy(int targetRegionId, EnergyType energyType, decimal amount)
    {
        var reservationPlan = new List<EnergyReservation>();

        if (!TryCreateReservationPlanCents(targetRegionId, energyType, EnergyVector.ToCents(amount), reservationPlan))
            return false;

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool CanReserveAnyEnergy(int targetRegionId, decimal amount)
    {
        return TryCreateAnyEnergyReservationPlanCents(targetRegionId, EnergyVector.ToCents(amount), new List<EnergyReservation>());
    }

    private bool TryReserveAnyEnergy(int targetRegionId, decimal amount)
    {
        var reservationPlan = new List<EnergyReservation>();

        if (!TryCreateAnyEnergyReservationPlanCents(targetRegionId, EnergyVector.ToCents(amount), reservationPlan))
            return false;

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool CanReserveEnergyCents(int targetRegionId, EnergyType energyType, int amountCents)
    {
        return TryCreateReservationPlanCents(targetRegionId, energyType, amountCents, new List<EnergyReservation>());
    }

    private bool TryCreateAnyEnergyReservationPlanCents(
        int targetRegionId,
        int amountCents,
        List<EnergyReservation> reservationPlan)
    {
        if (amountCents <= 0)
            return true;

        var remainingCents = amountCents;
        var initialPlanCount = reservationPlan.Count;

        foreach (var energyType in EnergyTypeEnum.Values.Mixed(1001).ToArray())
        {
            if (remainingCents <= 0)
                return true;

            var available = GetReservableEnergyCents(targetRegionId, energyType);
            var reserved = available < remainingCents ? available : remainingCents;

            if (reserved <= 0)
                continue;

            if (!TryCreateReservationPlanCents(targetRegionId, energyType, reserved, reservationPlan))
            {
                reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
                return false;
            }

            remainingCents -= reserved;
        }

        if (remainingCents <= 0)
            return true;

        reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
        return false;
    }

    private bool TryCreateReservationPlanCents(
        int targetRegionId,
        EnergyType energyType,
        int requiredCents,
        List<EnergyReservation> reservationPlan)
    {
        if (requiredCents <= 0)
            return true;

        var pathCostsByRegion = GetPathCostsToRegion(targetRegionId, energyType);

        var sources = GetEnergySourcesSortedByPathCost(energyType, pathCostsByRegion);
        var remainingCents = requiredCents;
        var initialPlanCount = reservationPlan.Count;

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];

            if (remainingCents <= 0)
                break;

            var energyByType = _regionEnergyByType[source.regionId];
            var availableAtSource = energyByType[energyType];
            var multiplierCents = 100 + source.pathCostCents;
            var deliverableCents = availableAtSource * 100 / Math.Max(1, multiplierCents);
            var deliveredCents = deliverableCents < remainingCents ? deliverableCents : remainingCents;
            var consumedCents = deliveredCents * multiplierCents / 100;

            if (consumedCents <= 0)
                continue;

            reservationPlan.Add(new EnergyReservation(source.regionId, energyType, consumedCents));
            remainingCents -= deliveredCents;
        }

        if (remainingCents <= 0)
            return true;

        reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
        return false;
    }

    private int GetReservableEnergyCents(int targetRegionId, EnergyType energyType)
    {
        var pathCostsByRegion = GetPathCostsToRegion(targetRegionId, energyType);

        var result = 0;

        foreach (var pair in _regionEnergyByType)
        {
            if (!pathCostsByRegion.TryGetValue(pair.Key, out var pathCost) || pathCost == int.MaxValue)
                continue;

            var multiplierCents = 100 + pathCost;
            result += pair.Value[energyType] * 100 / Math.Max(1, multiplierCents);
        }

        return result;
    }

    private Dictionary<int, int> GetPathCostsToRegion(int targetRegionId, EnergyType energyType)
    {
        var key = new PathCostCacheKey(targetRegionId, energyType);

        if (!_pathCostCache.TryGetValue(key, out var pathCosts))
        {
            pathCosts = EnergyTransportUtil.GetCheapestPathCostCentsToRegion(
                _regionNeighborsByRegion,
                targetRegionId,
                energyType
            );

            _pathCostCache[key] = pathCosts;
        }

        return pathCosts;
    }

    private List<EnergySource> GetEnergySourcesSortedByPathCost(
        EnergyType energyType,
        IReadOnlyDictionary<int, int> pathCostsByRegion)
    {
        var result = new List<EnergySource>();

        foreach (var pair in _regionEnergyByType)
        {
            var amount = pair.Value[energyType];

            if (amount <= 0 || !pathCostsByRegion.TryGetValue(pair.Key, out var pathCost) || pathCost == int.MaxValue)
                continue;

            result.Add(new EnergySource(pair.Key, pathCost));
        }

        result.Sort((first, second) =>
        {
            var pathCompare = first.pathCostCents.CompareTo(second.pathCostCents);
            return pathCompare != 0 ? pathCompare : first.regionId.CompareTo(second.regionId);
        });

        return result;
    }

    private void ApplyReservationPlan(List<EnergyReservation> reservationPlan)
    {
        for (var i = 0; i < reservationPlan.Count; i++)
        {
            var reservation = reservationPlan[i];
            var energyByType = _regionEnergyByType[reservation.regionId];

            energyByType[reservation.energyType] -= reservation.amount;
            _availableEnergyByType[reservation.energyType] -= reservation.amount;
        }
    }

    private readonly struct EnergySource
    {
        public readonly int regionId;
        public readonly int pathCostCents;

        public EnergySource(int regionId, int pathCostCents)
        {
            this.regionId = regionId;
            this.pathCostCents = pathCostCents;
        }
    }

    private readonly struct EnergyReservation
    {
        public readonly int regionId;
        public readonly EnergyType energyType;
        public readonly int amount;

        public EnergyReservation(int regionId, EnergyType energyType, int amount)
        {
            this.regionId = regionId;
            this.energyType = energyType;
            this.amount = amount;
        }
    }

    private readonly struct PathCostCacheKey
    {
        private readonly int _targetRegionId;
        private readonly EnergyType _energyType;

        public PathCostCacheKey(int targetRegionId, EnergyType energyType)
        {
            _targetRegionId = targetRegionId;
            _energyType = energyType;
        }
    }
}
