using System;
using System.Collections.Generic;
using UnityEngine;

public class IngredientSpawner : MonoBehaviour, IPropDeltaHandler, IBuildingBootable
{
    [SerializeField] private List<Transform> _spawnPoints;
    [SerializeField] private RecipeGenerator _recipeGenerator;
    [SerializeField, Min(0f)] private float _overflowSpawnRadius = 0.25f;
    [SerializeField, Min(0f)] private float _overflowSpawnHeightStep = 0.02f;

    private int _spawnedCount;
    private int _spawnSeed;

    public int SequenceNumber => 1;

    private void OnDestroy()
    {
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    public void Boot(Building building)
    {
        _spawnSeed = CreateSpawnSeed(building);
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
    }

    private int GetSpawnPointIndex(int spawnIndex)
    {
        if (_spawnPoints == null || _spawnPoints.Count == 0)
            return -1;

        var count = _spawnPoints.Count;
        var offset = RandomUtil.Range(0, count, _spawnSeed, 61001);
        var step = RandomUtil.Range(1, count, _spawnSeed, 61002);

        while (GreatestCommonDivisor(step, count) != 1)
            step++;

        return (offset + spawnIndex % count * step) % count;
    }

    private List<IngredientData> GetSpawnItems(Recipe recipe, int recipeCount)
    {
        var spawnItems = new List<IngredientData>();

        if (recipe == null)
            return spawnItems;

        for (var recipeIteration = 0; recipeIteration < recipeCount; recipeIteration++)
        {
            for (var recipeItemIndex = 0; recipeItemIndex < recipe.items.Count; recipeItemIndex++)
            {
                var ingredients = new List<IngredientData>();
                var recipeSeedIndex = RandomUtil.Hash(recipeIteration, recipeItemIndex);
                SplitIngredient(recipe.items[recipeItemIndex], recipeSeedIndex, 0, ingredients);

                for (var i = 0; i < ingredients.Count; i++)
                    spawnItems.Add(ingredients[i]);
            }
        }

        return spawnItems;
    }

    private void SplitIngredient(
        IngredientData ingredientData,
        int recipeIndex,
        int salt,
        List<IngredientData> result)
    {
        if (ingredientData == null)
            return;

        var shouldCrash = ingredientData.From.Count > 0 &&
                          RandomUtil.Value01(_spawnSeed, recipeIndex, salt) < ingredientData.ChanceToCrash;

        if (!shouldCrash)
        {
            result.Add(ingredientData);
            return;
        }

        for (var i = 0; i < ingredientData.From.Count; i++)
        {
            var fromIngredient = ingredientData.From[i];

            for (var count = 0; count < fromIngredient.count; count++)
            {
                var nextSalt = RandomUtil.Hash(salt, i, count);
                SplitIngredient(fromIngredient.ingredient, recipeIndex, nextSalt, result);
            }
        }
    }

    private void TrySpawn(int spawnIndex, IngredientData ingredientData)
    {
        if (spawnIndex < _spawnedCount)
            return;

        var spawnPointIndex = GetSpawnPointIndex(spawnIndex);

        if (spawnPointIndex < 0 || spawnPointIndex >= _spawnPoints.Count || _spawnPoints[spawnPointIndex] == null)
            return;

        var spawnPoint = _spawnPoints[spawnPointIndex];
        var persistentId = CreatePersistentId(spawnIndex);
        var position = GetSpawnPosition(spawnPoint, spawnIndex);

        IngredientPool.SpawnIngredient(
            ingredientData,
            position,
            spawnPoint.rotation,
            _spawnSeed,
            spawnIndex,
            persistentId
        );

        _spawnedCount++;
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    private static int CreateSpawnSeed(Building building)
    {
        var id = building != null ? building.ProceduralPropInstanceId : null;

        if (id == null)
            return 0;

        return RandomUtil.Hash(WorldParameters.Seed, id.ChunkIndex.x, id.ChunkIndex.y, id.StableId, 53001);
    }

    private int CreatePersistentId(int spawnIndex)
    {
        return 1 + (RandomUtil.Hash(_spawnSeed, spawnIndex, 53002) & int.MaxValue) % (int.MaxValue - 1);
    }

    private Vector3 GetSpawnPosition(Transform spawnPoint, int spawnIndex)
    {
        var position = spawnPoint.position;

        if (_spawnPoints == null || _spawnPoints.Count == 0)
            return position;

        var cycle = spawnIndex / _spawnPoints.Count;

        if (cycle <= 0 || _overflowSpawnRadius <= 0f)
            return position;

        var angle = RandomUtil.Value01(_spawnSeed, spawnIndex, 62001) * Mathf.PI * 2f;
        var radius = _overflowSpawnRadius * cycle;
        var offset = new Vector3(Mathf.Cos(angle) * radius, _overflowSpawnHeightStep * cycle, Mathf.Sin(angle) * radius);
        return position + offset;
    }

    private static int GreatestCommonDivisor(int first, int second)
    {
        first = Mathf.Abs(first);
        second = Mathf.Abs(second);

        while (second != 0)
        {
            var remainder = first % second;
            first = second;
            second = remainder;
        }

        return Mathf.Max(1, first);
    }

    [Serializable]
    private struct IngredientSpawnerDelta
    {
        public int spawnedCount;
    }
}
