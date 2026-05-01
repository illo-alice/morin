using System.Collections.Generic;
using UnityEngine;

public class EnergyRegistry : MonoBehaviour, IBootable
{
    [SerializeField] private PreGeneratorBoot _preGeneratorBoot;
    [SerializeField] private int _sequenceNumber;
    
    public Dictionary<int, Region> regions;
    public Dictionary<int, List<int>> neighborsByRegion;
    
    public readonly Dictionary<int, EnergyVector> energyByRegionId = new();
    
    public int BootSequenceNumber => _sequenceNumber;
    
    public static EnergyRegistry instance;
    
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
        
        instance = this;
    }
}
