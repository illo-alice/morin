using System;
using System.Collections.Generic;
using UnityEngine;

public class RecipeGenerator : MonoBehaviour, IBuildingBootable
{
    [SerializeField] private int _weakSize = 3;
    [SerializeField] private int _normalSize = 6;
    [SerializeField] private int _strongSize = 9;
    [SerializeField] private int _sequenceNumber;
    [SerializeField, TextArea(3, 10)] private string _correctRecipeIngredients;
    
    private Dictionary<Recipe.Key, Recipe> _recipes = new();
    private ProceduralPropInstanceId _propInstanceId;
    private BuildingData _buildingData;
    private Recipe.Key _currentKey;
    
    public int SequenceNumber => _sequenceNumber;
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
        UpdateCurrentRecipeIngredients();
    }
    
    public Recipe Get(Recipe.Key key)
    {
        var expectedSize = GetRecipeSize(key.mobLevel);
        var recipe = _recipes.TryGetValue(key, out var existingRecipe) && IsRecipeComplete(existingRecipe, expectedSize)
            ? existingRecipe
            : GenerateRecipe(key, expectedSize);

        if (key.Equals(_currentKey))
            UpdateCurrentRecipeIngredients(recipe);

        return recipe;
    }

    public bool HasCompleteRecipe(Recipe.Key key)
    {
        var expectedSize = GetRecipeSize(key.mobLevel);
        return _recipes.TryGetValue(key, out var recipe) && IsRecipeComplete(recipe, expectedSize);
    }

    private Recipe GenerateRecipe(Recipe.Key key, int size)
    {
        var recipeHash = CreateRecipeSeed(key);
        var recipe = new Recipe();
        
        for (int i = 0; i < size; i++)
        {
            var definition = GetDefinition(key.biomeType, recipeHash, i);
            
            if (definition != null)
                recipe.items.Add(definition);
        }

        if (IsRecipeComplete(recipe, size))
            _recipes[key] = recipe;
        
        return recipe;
    }

    private int GetRecipeSize(MobLevel mobLevel)
    {
        return mobLevel switch
        {
            MobLevel.Weak => _weakSize,
            MobLevel.Normal => _normalSize,
            MobLevel.Strong => _strongSize,
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private static bool IsRecipeComplete(Recipe recipe, int expectedSize)
    {
        return recipe?.items != null && recipe.items.Count >= expectedSize;
    }

    private CMSContent GetDefinition(BiomeType biomeType, int recipeHash, int i)
    {
        return IngredientContent.TryGetRandom(biomeType, recipeHash, i, out var content, out _) ? content : null;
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

    private void UpdateCurrentRecipeIngredients()
    {
        UpdateCurrentRecipeIngredients(CurrentRecipe);
    }

    private void UpdateCurrentRecipeIngredients(Recipe recipe)
    {
        if (recipe == null || recipe.items == null || recipe.items.Count == 0)
        {
            _correctRecipeIngredients = string.Empty;
            return;
        }

        var lines = new string[recipe.items.Count];

        for (var i = 0; i < recipe.items.Count; i++)
        {
            var ingredient = recipe.items[i];
            var ingredientName = GetContentName(ingredient);

            lines[i] = $"{i + 1}. {ingredientName}";
        }

        _correctRecipeIngredients = string.Join("\n", lines);
    }

    private static string GetContentName(CMSContent content)
    {
        if (content == null)
            return "Ingredient #null";

        return content.TryGet<IContentDisplayFeature>(out var display) &&
               !string.IsNullOrWhiteSpace(display.DisplayName)
            ? display.DisplayName
            : $"Ingredient #{content.Id}";
    }
}
