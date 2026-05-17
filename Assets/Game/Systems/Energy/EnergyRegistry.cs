using System;
using System.Collections.Generic;
using UnityEngine;

public class EnergyRegistry : MonoBehaviour, IVoidBootable, IEnergyService, ISaveable, ISaveKeyProvider
{
    [SerializeField] private PreGeneratorBoot _preGeneratorBoot;
    [SerializeField] private int _sequenceNumber = 2;
    
    public Dictionary<int, Region> regions;
    public Dictionary<int, List<int>> neighborsByRegion;
    
    public readonly Dictionary<int, EnergyVector> energyByRegionId = new();
    
    public int BootSequenceNumber => _sequenceNumber;
    public string SaveKey => "world.energy_registry";
    
    public static EnergyRegistry Instance => G.TryGet<EnergyRegistry>(out var instance) ? instance : null;

    private void OnDestroy()
    {
        G.Unregister(this);
        G.Unregister<IEnergyService>(this);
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
        
        G.Register(this);
        G.Register<IEnergyService>(this);

        if (SaveManager.Instance != null)
            SaveManager.Instance.TryRestore(this);
    }

    public bool AddEnergyCents(int regionId, EnergyType energyType, int cents)
    {
        if (cents <= 0)
            return false;

        if (!energyByRegionId.TryGetValue(regionId, out var energy))
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} has no energy entry for region {regionId}.", this);
            return false;
        }

        energyByRegionId[regionId] = energy.AddCents(energyType, cents);
        return true;
    }

    public EnergyVector GetEnergy(int regionId)
    {
        return energyByRegionId.TryGetValue(regionId, out var energy) ? energy : default;
    }

    public bool TryConsumeEnergyCents(int regionId, EnergyType energyType, int cents)
    {
        if (cents <= 0)
            return false;

        if (!energyByRegionId.TryGetValue(regionId, out var energy))
        {
            Debug.LogWarning($"{nameof(EnergyRegistry)} has no energy entry for region {regionId}.", this);
            return false;
        }

        if (!energy.HasAtLeastCents(energyType, cents))
            return false;

        energyByRegionId[regionId] = energy.SubtractCents(energyType, cents);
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
            var amount = cost.GetCents(energyType);

            if (amount <= 0)
                continue;

            if (!energy.HasAtLeastCents(energyType, amount))
                return false;
        }

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            energy = energy.SubtractCents(energyType, cost.GetCents(energyType));
        }

        energyByRegionId[regionId] = energy;
        return true;
    }

    public int GetTransferCostCents(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        if (sourceRegionId == targetRegionId)
            return 0;

        if (neighborsByRegion == null || neighborsByRegion.Count == 0)
            return int.MaxValue;

        var pathCosts = EnergyTransportUtil.GetCheapestPathCostCentsToRegion(neighborsByRegion, targetRegionId, energyType);
        return pathCosts.TryGetValue(sourceRegionId, out var cost) ? cost : int.MaxValue;
    }

    public int GetTransferableAmountCents(int sourceRegionId, int targetRegionId, EnergyType energyType)
    {
        if (!energyByRegionId.TryGetValue(sourceRegionId, out var sourceEnergy))
            return 0;

        var availableAtSource = sourceEnergy.GetCents(energyType);

        if (availableAtSource <= 0)
            return 0;

        var transportCost = GetTransferCostCents(sourceRegionId, targetRegionId, energyType);

        if (transportCost == int.MaxValue)
            return 0;

        var multiplierCents = 100 + transportCost;
        return availableAtSource * 100 / Mathf.Max(1, multiplierCents);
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
            var deliveredAmount = deliveredEnergy.GetCents(energyType);

            if (deliveredAmount <= 0)
                continue;

            var transportCost = GetTransferCostCents(sourceRegionId, targetRegionId, energyType);

            if (transportCost == int.MaxValue)
                return false;

            var multiplierCents = 100 + transportCost;
            var consumedAmount = deliveredAmount * multiplierCents / 100;

            if (!sourceEnergy.HasAtLeastCents(energyType, consumedAmount))
                return false;

            consumedByType = consumedByType.AddCents(energyType, consumedAmount);
        }

        if (deliveredEnergy.IsEmpty)
            return false;

        var targetEnergy = energyByRegionId[targetRegionId];

        for (var i = 0; i < EnergyTypeEnum.Values.Length; i++)
        {
            var energyType = EnergyTypeEnum.Values[i];
            sourceEnergy = sourceEnergy.SubtractCents(energyType, consumedByType.GetCents(energyType));
            targetEnergy = targetEnergy.AddCents(energyType, deliveredEnergy.GetCents(energyType));
        }

        energyByRegionId[sourceRegionId] = sourceEnergy;
        energyByRegionId[targetRegionId] = targetEnergy;
        return true;
    }

    public bool TryCaptureSave(out string json)
    {
        var state = new State
        {
            entries = new List<Entry>(energyByRegionId.Count)
        };

        foreach (var pair in energyByRegionId)
        {
            state.entries.Add(new Entry
            {
                regionId = pair.Key,
                energy = pair.Value
            });
        }

        json = JsonUtility.ToJson(state);
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        var state = JsonUtility.FromJson<State>(json);

        if (state?.entries == null)
            return;

        for (var i = 0; i < state.entries.Count; i++)
        {
            var entry = state.entries[i];

            if (!energyByRegionId.ContainsKey(entry.regionId))
                continue;

            energyByRegionId[entry.regionId] = entry.energy;
        }
    }

    [Serializable]
    private sealed class State
    {
        public List<Entry> entries = new();
    }

    [Serializable]
    private sealed class Entry
    {
        public int regionId;
        public EnergyVector energy;
    }
}
