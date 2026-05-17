using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class IngredientData : IItemStackFeature, IContentDisplayFeature, IInventoryIconFeature
{
    public int StableId { get; set; }
    public string DisplayName { get; set; }
    public string Description { get; set; }
    public Sprite InventoryIcon { get; set; }
    public int MaxCountInSlot { get; set; }
    public BiomeType BiomeType { get; set; }
    public int FlaskPrefabIndex { get; set; }
    public float LiquidLevel { get; set; }
    public float LiquidDensity { get; set; }
    public Color LiquidColor { get; set; }
    public Color LiquidColor2 { get; set; }
    public Color RimColor { get; set; }
    public Color MurkColor { get; set; }
    public float Murkiness { get; set; }
    public float Scale { get; set; }
    public float Viscosity { get; set; }
    public float BubblesOpacity { get; set; }
    public float ChanceToChooseCrash { get; set; }
    public float ChanceToChooseCollect { get; set; }
    public float ChanceToCrash { get; set; }
    public float ChanceToCollect { get; set; }
    public List<FromIngredientData> From { get; } = new();
}

[Serializable]
public struct FromIngredientData
{
    public IngredientData ingredient;
    public int count;
}
