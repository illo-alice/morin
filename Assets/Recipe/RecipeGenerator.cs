using System;
using System.Collections.Generic;
using UnityEngine;

public class RecipeGenerator : MonoBehaviour, IBuildingBootable
{
    [SerializeField] private int _weakSize = 3;
    [SerializeField] private int _normalSize = 6;
    [SerializeField] private int _strongSize = 9;
    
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
        _currentKey = new Recipe.Key(
            _buildingData.biomeType,
            _buildingData.mobType,
            _buildingData.spiritType,
            _buildingData.mobLevel
        );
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

        var recipeHash = CreateRecipeSeed(key);
        var recipe = new Recipe();
        
        for (int i = 0; i < size; i++)
        {
            var definition = GetDefinition(key.biomeType, recipeHash, i);
            
            if (definition != null)
                recipe.items.Add(definition);
        }
        
        _recipes.Add(key, recipe);
        
        return recipe;
    }

    private IngredientData GetDefinition(BiomeType biomeType, int recipeHash, int i)
    {
        return IngredientPool.TryGetRandomIngredient(biomeType, recipeHash, i, out var data) ? data : null;
    }

    private int CreateRecipeSeed(Recipe.Key key)
    {
        var chunkIndex = _propInstanceId != null ? _propInstanceId.ChunkIndex : Vector2Int.zero;
        var stableId = _propInstanceId != null ? _propInstanceId.StableId : 0;

        return RandomUtil.Hash(
            WorldParameters.Seed,
            chunkIndex.x,
            chunkIndex.y,
            stableId,
            key.GetDeterministicHash(),
            54001
        );
    }
}
