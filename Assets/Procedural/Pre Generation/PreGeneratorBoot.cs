using System;
using System.Collections.Generic;
using UnityEngine;

public class PreGeneratorBoot : MonoBehaviour, IBootable
{
    public void Boot()
    {
        PreGeneratorData.buildings = PreGenerator.Generate<PreBuildingsModule, List<BuildingData>>();
    }
}

public static class PreGeneratorData
{
    public static List<BuildingData> buildings;
}