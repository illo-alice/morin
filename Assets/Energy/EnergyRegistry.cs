using System.Collections.Generic;
using UnityEngine;

public class EnergyRegistry : MonoBehaviour, IBootable
{
    [SerializeField] private PreGeneratorBoot _preGeneratorBoot;
    [SerializeField] private int _sequenceNumber = 2;
    
    public Dictionary<int, Region> regions;
    public Dictionary<int, List<int>> neighborsByRegion;
    
    public readonly Dictionary<int, EnergyVector> energyByRegionId = new();
    
    public int BootSequenceNumber => _sequenceNumber;
    
    public static EnergyRegistry Instance { get; private set; }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
    
    public void Boot()
    {
        if (_preGeneratorBoot == null || _preGeneratorBoot.currentData == null)
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} requires generated region data before boot.", this);
            return;
        }

        var data = _preGeneratorBoot.currentData.Get<RegionPreGenerationData>();
        if (data == null)
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} could not find {nameof(RegionPreGenerationData)}.", this);
            return;
        }
        
        regions = new Dictionary<int, Region>(data.regions);
        neighborsByRegion = new Dictionary<int, List<int>>();
        energyByRegionId.Clear();

        foreach (var pair in data.neighborsByRegion)
            neighborsByRegion[pair.Key] = new List<int>(pair.Value);

        foreach (var region in regions.Keys)
            energyByRegionId[region] = default;
        
        Instance = this;
    }

    public bool AddEnergy(int regionId, EnergyType energyType, float amount)
    {
        if (amount <= 0f)
            return false;

        if (!energyByRegionId.TryGetValue(regionId, out var energy))
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} has no energy entry for region {regionId}.", this);
            return false;
        }

        energyByRegionId[regionId] = energy.Add(energyType, amount);
        return true;
    }

    public EnergyVector GetEnergy(int regionId)
    {
        return energyByRegionId.TryGetValue(regionId, out var energy) ? energy : default;
    }

    public bool TryConsumeEnergy(int regionId, EnergyType energyType, float amount)
    {
        if (amount <= 0f)
            return false;

        if (!energyByRegionId.TryGetValue(regionId, out var energy))
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} has no energy entry for region {regionId}.", this);
            return false;
        }

        if (energy.Get(energyType) + 0.0001f < amount)
            return false;

        energyByRegionId[regionId] = energy.Subtract(energyType, amount);
        return true;
    }

    public bool TryConsumeEnergy(int regionId, EnergyVector cost)
    {
        if (cost.IsEmpty)
            return true;

        if (!energyByRegionId.TryGetValue(regionId, out var energy))
            return false;

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var amount = cost.Get(energyType);

            if (amount <= 0f)
                continue;

            if (energy.Get(energyType) + 0.0001f < amount)
                return false;
        }

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            energy = energy.Subtract(energyType, cost.Get(energyType));
        }

        energyByRegionId[regionId] = energy;
        return true;
    }

    public float GetTransferCost(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        if (sourceRegionId == targetRegionId)
            return 0f;

        if (neighborsByRegion == null || neighborsByRegion.Count == 0)
            return float.PositiveInfinity;

        var pathCosts = EnergyTransportUtil.GetCheapestPathCostsToRegion(neighborsByRegion, targetRegionId, energyType);
        return pathCosts.TryGetValue(sourceRegionId, out var cost) ? cost : float.PositiveInfinity;
    }

    public float GetTransferableAmount(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        if (!energyByRegionId.TryGetValue(sourceRegionId, out var sourceEnergy))
            return 0f;

        var availableAtSource = sourceEnergy.Get(energyType);

        if (availableAtSource <= 0f)
            return 0f;

        var transportCost = GetTransferCost(sourceRegionId, targetRegionId, energyType);

        if (float.IsPositiveInfinity(transportCost))
            return 0f;

        return availableAtSource / (1f + Mathf.Max(0f, transportCost));
    }

    public bool TryTransferEnergy(int sourceRegionId, int targetRegionId, EnergyVector deliveredEnergy)
    {
        if (!energyByRegionId.TryGetValue(sourceRegionId, out var sourceEnergy))
            return false;

        if (!energyByRegionId.ContainsKey(targetRegionId))
            return false;

        var consumedByType = default(EnergyVector);

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            var deliveredAmount = deliveredEnergy.Get(energyType);

            if (deliveredAmount <= 0f)
                continue;

            var transportCost = GetTransferCost(sourceRegionId, targetRegionId, energyType);

            if (float.IsPositiveInfinity(transportCost))
                return false;

            var consumedAmount = deliveredAmount * (1f + Mathf.Max(0f, transportCost));

            if (sourceEnergy.Get(energyType) + 0.0001f < consumedAmount)
                return false;

            consumedByType = consumedByType.Add(energyType, consumedAmount);
        }

        if (deliveredEnergy.IsEmpty)
            return false;

        var targetEnergy = energyByRegionId[targetRegionId];

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            sourceEnergy = sourceEnergy.Subtract(energyType, consumedByType.Get(energyType));
            targetEnergy = targetEnergy.Add(energyType, deliveredEnergy.Get(energyType));
        }

        energyByRegionId[sourceRegionId] = sourceEnergy;
        energyByRegionId[targetRegionId] = targetEnergy;
        return true;
    }
}
