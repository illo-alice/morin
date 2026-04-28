using System;
using System.Collections.Generic;
using UnityEngine;

public class RecipeGenerator : MonoBehaviour, IBuildingBootable
{
    [SerializeField] private int _weakSize = 3;
    [SerializeField] private int _normalSize = 6;
    [SerializeField] private int _strongSize = 9;
    [SerializeField] private IngredientDefinition[] _ingredientDefinitions;
    
    private List<IngredientDefinition> _spawnableDefinitions = new();
    private Dictionary<Recipe.Key, Recipe> _recipes = new();
    private ProceduralPropInstanceId _propInstanceId;
    private BuildingData _buildingData;
    private Recipe.Key _currentKey;
    
    public int SequenceNumber => 0;
    public Recipe CurrentRecipe => Get(_currentKey);

    public void Boot(Building building)
    {
        _buildingData = building.Data;
        _propInstanceId = building.ProceduralPropInstanceId;
        _currentKey = new Recipe.Key(_buildingData.mobType, _buildingData.spiritType, _buildingData.mobLevel);

        foreach (var definition in _ingredientDefinitions)
        {
            if (definition.Spawnable)
                _spawnableDefinitions.Add(definition);
        }
    }
    
    public Recipe Get(Recipe.Key key)
    {
        return _recipes.TryGetValue(key, out var recipe) ? recipe : GenerateRecipe(key);
    }

    private Recipe GenerateRecipe(Recipe.Key key)
    {
        var size = key.mobLevel switch
        {
            MobLevel.Weak => _weakSize,
            MobLevel.Normal => _normalSize,
            MobLevel.Strong => _strongSize,
            _ => throw new ArgumentOutOfRangeException()
        };

        var recipeHash = RandomUtil.Hash(key.GetHashCode(), _propInstanceId.StableId);

        var recipe = new Recipe();
        
        for (int i = 0; i < size; i++)
        {
            var definition = GetDefinition(recipeHash, i);
            
            recipe.items.Add(definition);
        }
        
        _recipes.Add(key, recipe);
        
        return recipe;
    }

    private IngredientDefinition GetDefinition(int recipeHash, int i)
    {
        var index = RandomUtil.Range(0, _spawnableDefinitions.Count, recipeHash, i);

        return _spawnableDefinitions[index];
    }
}
