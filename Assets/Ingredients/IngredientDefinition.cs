using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Ingredient", menuName = "Inventory/Ingredient")]
public class IngredientDefinition : InventoryItemDefinition
{
    [SerializeField] private bool _spawnable = true;
    public bool Spawnable => _spawnable;

    [SerializeField] private List<FromIngredient> _from;
    public List<FromIngredient> From => _from;

    [SerializeField] private float _chanceToCrash;
    public float ChanceToCrash => _chanceToCrash;
    
    [SerializeField] private Ingredient _prefab;
    public Ingredient Prefab => _prefab;
}

[Serializable]
public struct FromIngredient
{
    public Ingredient ingredient;
    public int count;
}
