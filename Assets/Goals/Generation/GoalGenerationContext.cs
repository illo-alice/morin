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
    private readonly Dictionary<EnergyType, float> _availableEnergyByType = new();
    private readonly Dictionary<int, Dictionary<EnergyType, float>> _regionEnergyByType = new();
    private readonly Dictionary<PropType, List<int>> _structureRegionsByType = new();
    private readonly Dictionary<PropType, List<StructureData>> _structuresByType = new();
    private readonly Dictionary<int, StructureData> _structuresById = new();
    private readonly Dictionary<int, List<int>> _regionNeighborsByRegion;
    private readonly Dictionary<PathCostCacheKey, Dictionary<int, float>> _pathCostCache = new();

    private int _randomIndex;

    public IReadOnlyDictionary<SpiritType, int> AvailableSpiritsByType => _availableSpiritsByType;
    public IReadOnlyDictionary<EnergyType, float> AvailableEnergyByType => _availableEnergyByType;

    public int TotalAvailableSpirits => _availableSpiritsByType.Values.Sum();
    public float TotalAvailableEnergy => _availableEnergyByType.Values.Sum();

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

        foreach (var structureType in PropTypeUtil.GoalStructureTypes)
        {
            context._structureRegionsByType[structureType] = new List<int>();
            context._structuresByType[structureType] = new List<StructureData>();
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
            context._availableEnergyByType[building.baseEnergyType] += building.energyCount;
            context.AddRegionEnergy(building.biomeRegionId, building.baseEnergyType, building.energyCount);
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

    public bool HasEnergy(float amount, EnergyType energyType)
    {
        if (amount <= 0f)
            return true;

        return _availableEnergyByType[energyType] >= amount;
    }

    public bool HasAnyEnergy(float amount)
    {
        return amount <= 0f || TotalAvailableEnergy >= amount;
    }

    public bool CanBurnSpirits(int amount, SpiritType? spiritType, int? furnaceId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return CanPayInStructureRegion(
            PropType.Furnace,
            furnaceId,
            amount,
            StructureEnergyCostUtil.GetFurnaceEnergyCostPerSpirit
        );
    }

    public bool TryReserveBurnSpirits(int amount, SpiritType? spiritType, int? furnaceId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return TryReserveInStructure(
            PropType.Furnace,
            furnaceId,
            amount,
            StructureEnergyCostUtil.GetFurnaceEnergyCostPerSpirit
        );
    }

    public bool CanHoldSpirits(int amount, float holdTime, SpiritType? spiritType, int? cageId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return CanPayInStructureRegion(
            PropType.Cage,
            cageId,
            amount * holdTime,
            StructureEnergyCostUtil.GetCageEnergyCostPerSpiritSecond
        );
    }

    public bool TryReserveHoldSpirits(int amount, float holdTime, SpiritType? spiritType, int? cageId)
    {
        if (!HasGoalSpirits(amount, spiritType))
            return false;

        return TryReserveInStructure(
            PropType.Cage,
            cageId,
            amount * holdTime,
            StructureEnergyCostUtil.GetCageEnergyCostPerSpiritSecond
        );
    }

    public bool CanDeliverEnergy(float amount, EnergyType? energyType, int? funnelId)
    {
        return CanDeliverEnergyToStructure(amount, energyType, funnelId);
    }

    public bool TryReserveDeliverEnergy(float amount, EnergyType? energyType, int? funnelId)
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

    public List<int> GetAvailableStructureIds(PropType propType)
    {
        var result = new List<int>();

        if (!_structuresByType.TryGetValue(propType, out var structures))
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

            if (structure == null || !_structureRegionsByType.ContainsKey(structure.propType))
                continue;

            _structureRegionsByType[structure.propType].Add(structure.biomeRegionId);
            _structuresByType[structure.propType].Add(structure);
            _structuresById[structure.stableId] = structure;
        }

        return this;
    }

    private void AddRegionEnergy(int regionId, EnergyType energyType, float amount)
    {
        if (!_regionEnergyByType.TryGetValue(regionId, out var energyByType))
        {
            energyByType = new Dictionary<EnergyType, float>();
            _regionEnergyByType[regionId] = energyByType;

            foreach (var type in EnergyTypeEnum.Values)
                energyByType[type] = 0f;
        }

        energyByType[energyType] += amount;
    }

    private bool HasGoalSpirits(int amount, SpiritType? spiritType)
    {
        return spiritType.HasValue
            ? HasSpirits(amount, spiritType.Value)
            : HasAnySpirits(amount);
    }

    private bool CanPayInStructureRegion(
        PropType propType,
        int? structureId,
        float multiplier,
        System.Func<int, EnergyVector> getCost)
    {
        if (structureId.HasValue)
            return TryGetStructure(propType, structureId.Value, out var structure) &&
                   CanPayInStructure(structure, multiplier, getCost);

        if (!_structuresByType.TryGetValue(propType, out var structures))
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
        float multiplier,
        System.Func<int, EnergyVector> getCost)
    {
        var cost = getCost(structure.stableId).Multiply(multiplier);

        return cost.IsEmpty || CanPayInRegion(structure.biomeRegionId, cost);
    }

    private bool TryReserveInStructure(
        PropType propType,
        int? structureId,
        float multiplier,
        System.Func<int, EnergyVector> getCost)
    {
        if (structureId.HasValue)
            return TryGetStructure(propType, structureId.Value, out var structure) &&
                   TryReserveForStructure(structure, multiplier, getCost);

        if (!_structuresByType.TryGetValue(propType, out var structures))
            return false;

        for (var i = 0; i < structures.Count; i++)
        {
            if (TryReserveForStructure(structures[i], multiplier, getCost))
                return true;
        }

        return false;
    }

    private bool TryReserveForStructure(StructureData structure, float multiplier, System.Func<int, EnergyVector> getCost)
    {
        var cost = getCost(structure.stableId).Multiply(multiplier);

        return cost.IsEmpty || TryReserveInRegion(structure.biomeRegionId, cost);
    }

    private bool CanDeliverEnergyToStructure(float amount, EnergyType? energyType, int? funnelId)
    {
        if (funnelId.HasValue)
            return TryGetStructureRegion(PropType.Funnel, funnelId.Value, out var regionId) &&
                   CanDeliverEnergyToRegion(amount, energyType, regionId);

        if (!_structureRegionsByType.TryGetValue(PropType.Funnel, out var funnelRegions))
            return false;

        for (var i = 0; i < funnelRegions.Count; i++)
        {
            if (CanDeliverEnergyToRegion(amount, energyType, funnelRegions[i]))
                return true;
        }

        return false;
    }

    private bool TryReserveDeliverEnergyToStructure(float amount, EnergyType? energyType, int? funnelId)
    {
        if (funnelId.HasValue)
            return TryGetStructureRegion(PropType.Funnel, funnelId.Value, out var regionId) &&
                   TryReserveDeliverEnergyToRegion(amount, energyType, regionId);

        if (!_structureRegionsByType.TryGetValue(PropType.Funnel, out var funnelRegions))
            return false;

        for (var i = 0; i < funnelRegions.Count; i++)
        {
            if (TryReserveDeliverEnergyToRegion(amount, energyType, funnelRegions[i]))
                return true;
        }

        return false;
    }

    private bool CanDeliverEnergyToRegion(float amount, EnergyType? energyType, int regionId)
    {
        return energyType.HasValue
            ? CanReserveEnergy(regionId, energyType.Value, amount)
            : CanReserveAnyEnergy(regionId, amount);
    }

    private bool TryReserveDeliverEnergyToRegion(float amount, EnergyType? energyType, int regionId)
    {
        return energyType.HasValue
            ? TryReserveEnergy(regionId, energyType.Value, amount)
            : TryReserveAnyEnergy(regionId, amount);
    }

    private bool TryGetStructureRegion(PropType propType, int structureId, out int regionId)
    {
        regionId = 0;

        if (!TryGetStructure(propType, structureId, out var structure))
            return false;

        regionId = structure.biomeRegionId;
        return true;
    }

    private bool TryGetStructure(PropType propType, int structureId, out StructureData structure)
    {
        if (!_structuresById.TryGetValue(structureId, out structure) || structure.propType != propType)
            return false;

        return true;
    }

    private bool CanPayInRegion(int targetRegionId, EnergyVector cost)
    {
        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var required = cost.Get(energyType);

            if (required <= 0f)
                continue;

            if (!CanReserveEnergy(targetRegionId, energyType, required))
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
            var required = cost.Get(energyType);

            if (required <= 0f)
                continue;

            if (!TryCreateReservationPlan(targetRegionId, energyType, required, reservationPlan))
                return false;
        }

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool CanReserveEnergy(int targetRegionId, EnergyType energyType, float amount)
    {
        return TryCreateReservationPlan(targetRegionId, energyType, amount, new List<EnergyReservation>());
    }

    private bool TryReserveEnergy(int targetRegionId, EnergyType energyType, float amount)
    {
        var reservationPlan = new List<EnergyReservation>();

        if (!TryCreateReservationPlan(targetRegionId, energyType, amount, reservationPlan))
            return false;

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool CanReserveAnyEnergy(int targetRegionId, float amount)
    {
        return TryCreateAnyEnergyReservationPlan(targetRegionId, amount, new List<EnergyReservation>());
    }

    private bool TryReserveAnyEnergy(int targetRegionId, float amount)
    {
        var reservationPlan = new List<EnergyReservation>();

        if (!TryCreateAnyEnergyReservationPlan(targetRegionId, amount, reservationPlan))
            return false;

        ApplyReservationPlan(reservationPlan);
        return true;
    }

    private bool TryCreateAnyEnergyReservationPlan(
        int targetRegionId,
        float amount,
        List<EnergyReservation> reservationPlan)
    {
        if (amount <= 0f)
            return true;

        var remainingAmount = amount;
        var initialPlanCount = reservationPlan.Count;

        foreach (var energyType in EnergyTypeEnum.Values.Mixed(1001).ToArray())
        {
            if (remainingAmount <= 0f)
                return true;

            var available = GetReservableEnergyAmount(targetRegionId, energyType);
            var reserved = available < remainingAmount ? available : remainingAmount;

            if (reserved <= 0f)
                continue;

            if (!TryCreateReservationPlan(targetRegionId, energyType, reserved, reservationPlan))
            {
                reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
                return false;
            }

            remainingAmount -= reserved;
        }

        if (remainingAmount <= 0f)
            return true;

        reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
        return false;
    }

    private bool TryCreateReservationPlan(
        int targetRegionId,
        EnergyType energyType,
        float requiredAmount,
        List<EnergyReservation> reservationPlan)
    {
        if (requiredAmount <= 0f)
            return true;

        var pathCostsByRegion = GetPathCostsToRegion(targetRegionId, energyType);

        var sources = GetEnergySourcesSortedByPathCost(energyType, pathCostsByRegion);
        var remainingAmount = requiredAmount;
        var initialPlanCount = reservationPlan.Count;

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];

            if (remainingAmount <= 0f)
                break;

            var energyByType = _regionEnergyByType[source.regionId];
            var availableAtSource = energyByType[energyType];
            var transportMultiplier = 1f + source.pathCost;
            var deliverableAmount = availableAtSource / transportMultiplier;
            var deliveredAmount = deliverableAmount < remainingAmount ? deliverableAmount : remainingAmount;
            var consumedAmount = deliveredAmount * transportMultiplier;

            if (consumedAmount <= 0f)
                continue;

            reservationPlan.Add(new EnergyReservation(source.regionId, energyType, consumedAmount));
            remainingAmount -= deliveredAmount;
        }

        if (remainingAmount <= 0.0001f)
            return true;

        reservationPlan.RemoveRange(initialPlanCount, reservationPlan.Count - initialPlanCount);
        return false;
    }

    private float GetReservableEnergyAmount(int targetRegionId, EnergyType energyType)
    {
        var pathCostsByRegion = GetPathCostsToRegion(targetRegionId, energyType);

        var result = 0f;

        foreach (var pair in _regionEnergyByType)
        {
            if (!pathCostsByRegion.TryGetValue(pair.Key, out var pathCost) || float.IsPositiveInfinity(pathCost))
                continue;

            result += pair.Value[energyType] / (1f + pathCost);
        }

        return result;
    }

    private Dictionary<int, float> GetPathCostsToRegion(int targetRegionId, EnergyType energyType)
    {
        var key = new PathCostCacheKey(targetRegionId, energyType);

        if (!_pathCostCache.TryGetValue(key, out var pathCosts))
        {
            pathCosts = EnergyTransportUtil.GetCheapestPathCostsToRegion(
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
        IReadOnlyDictionary<int, float> pathCostsByRegion)
    {
        var result = new List<EnergySource>();

        foreach (var pair in _regionEnergyByType)
        {
            var amount = pair.Value[energyType];

            if (amount <= 0f || !pathCostsByRegion.TryGetValue(pair.Key, out var pathCost) || float.IsPositiveInfinity(pathCost))
                continue;

            result.Add(new EnergySource(pair.Key, pathCost));
        }

        result.Sort((first, second) =>
        {
            var pathCompare = first.pathCost.CompareTo(second.pathCost);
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
        public readonly float pathCost;

        public EnergySource(int regionId, float pathCost)
        {
            this.regionId = regionId;
            this.pathCost = pathCost;
        }
    }

    private readonly struct EnergyReservation
    {
        public readonly int regionId;
        public readonly EnergyType energyType;
        public readonly float amount;

        public EnergyReservation(int regionId, EnergyType energyType, float amount)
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
