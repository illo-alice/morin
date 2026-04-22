using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PreGeneratorBoot : MonoBehaviour, IBootable
{
    public int BootSequenceNumber => 1;

    public readonly UnityEvent<PreGeneratorData> OnDataReady = new();

    public PreGeneratorData currentData;
    
    public void Boot()
    {
        var data = new PreGeneratorData
        {
            buildings = PreGenerator.Generate<PreBuildingsModule, List<BuildingData>>(),
        };
        
        currentData = data;
        OnDataReady.Invoke(data);
    }
    
    public void EndPreGeneration()
    {
        currentData = null;
    }
}

public class PreGeneratorData
{
    public List<BuildingData> buildings;
}