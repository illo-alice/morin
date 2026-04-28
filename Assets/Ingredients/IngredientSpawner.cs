using System;
using System.Collections.Generic;
using UnityEngine;

public class IngredientSpawner : MonoBehaviour, IPropDeltaHandler, IBuildingBootable
{
    [SerializeField] private List<Transform> _spawnPoints;
    [SerializeField] private RecipeGenerator _recipeGenerator;

    private int _spawnedCount;
    private int _deltaId;

    public int SequenceNumber => 1;

    private void OnDestroy()
    {
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    public void Boot(Building building)
    {
        var spawnItems = GetSpawnItems(_recipeGenerator.CurrentRecipe, Mathf.Max(0, building.Data.energyCount));

        for (var i = 0; i < spawnItems.Count; i++)
            TrySpawn(i, spawnItems[i]);
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        if (_spawnedCount == 0)
        {
            deltaJson = null;
            return false;
        }

        var delta = new IngredientSpawnerDelta
        {
            spawnedCount = _spawnedCount
        };

        deltaJson = JsonUtility.ToJson(delta);
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        _spawnedCount = 0;

        if (!string.IsNullOrEmpty(deltaJson))
        {
            var delta = JsonUtility.FromJson<IngredientSpawnerDelta>(deltaJson);
            _spawnedCount = delta.spawnedCount;
        }
    }
    
    public void SetId(PropDeltaKey id)
    {
        _deltaId = id.GetHashCode();
    }

    private int GetSpawnPointIndex(int spawnIndex)
    {
        return RandomUtil.Range(0, _spawnPoints.Count, _deltaId, spawnIndex);
    }

    private List<Ingredient> GetSpawnItems(Recipe recipe, int recipeCount)
    {
        var spawnItems = new List<Ingredient>();

        for (var recipeIteration = 0; recipeIteration < recipeCount; recipeIteration++)
        {
            for (var recipeItemIndex = 0; recipeItemIndex < recipe.items.Count; recipeItemIndex++)
            {
                var ingredients = new List<Ingredient>();
                var recipeSeedIndex = RandomUtil.Hash(recipeIteration, recipeItemIndex);
                SplitIngredient(recipe.items[recipeItemIndex], recipeSeedIndex, 0, ingredients);

                for (var i = 0; i < ingredients.Count; i++)
                    spawnItems.Add(ingredients[i]);
            }
        }

        return spawnItems;
    }

    private void SplitIngredient(
        IngredientDefinition ingredientDefinition,
        int recipeIndex,
        int salt,
        List<Ingredient> result)
    {
        var shouldCrash = ingredientDefinition.From.Count > 0 &&
                          RandomUtil.Value01(_deltaId, recipeIndex, salt) < ingredientDefinition.ChanceToCrash;

        if (!shouldCrash)
        {
            result.Add(ingredientDefinition.Prefab);
            return;
        }

        for (var i = 0; i < ingredientDefinition.From.Count; i++)
        {
            var fromIngredient = ingredientDefinition.From[i];

            for (var count = 0; count < fromIngredient.count; count++)
            {
                var nextSalt = RandomUtil.Hash(salt, i, count);
                SplitIngredient(fromIngredient.ingredient.Definition, recipeIndex, nextSalt, result);
            }
        }
    }

    private void TrySpawn(int spawnIndex, Ingredient ingredientPrefab)
    {
        if (spawnIndex < _spawnedCount)
            return;

        var spawnPointIndex = GetSpawnPointIndex(spawnIndex);
        var spawnPoint = _spawnPoints[spawnPointIndex];
        PersistentWorldObjectUtility.Spawn(
            ingredientPrefab.gameObject,
            spawnPoint.position,
            spawnPoint.rotation
        );

        _spawnedCount++;
    }

    [Serializable]
    private struct IngredientSpawnerDelta
    {
        public int spawnedCount;
    }
}
