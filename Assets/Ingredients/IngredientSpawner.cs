using System;
using System.Collections.Generic;
using UnityEngine;

public class IngredientSpawner : MonoBehaviour, IPropDeltaHandler, IBuildingBootable
{
    [SerializeField] private List<Transform> _spawnPoints;
    [SerializeField] private RecipeGenerator _recipeGenerator;
    [SerializeField] private int _sequenceNumber;
    private int _spawnedCount;
    private int _spawnSeed;
    private readonly HashSet<int> _spawnedSlots = new();
    private readonly HashSet<int> _usedSpawnPointIndices = new();

    public int SequenceNumber => _sequenceNumber;

    private enum IngredientSpawnMethod
    {
        Crash,
        Collect
    }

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
        if (_spawnedSlots.Count == 0)
        {
            deltaJson = null;
            return false;
        }

        var delta = new IngredientSpawnerDelta
        {
            spawnedSlots = ToArray(_spawnedSlots),
            usedSpawnPointIndices = ToArray(_usedSpawnPointIndices)
        };

        deltaJson = JsonUtility.ToJson(delta);
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        _spawnedCount = 0;
        _spawnedSlots.Clear();
        _usedSpawnPointIndices.Clear();

        if (!string.IsNullOrEmpty(deltaJson))
        {
            var delta = JsonUtility.FromJson<IngredientSpawnerDelta>(deltaJson);

            AddRange(_spawnedSlots, delta.spawnedSlots);
            AddRange(_usedSpawnPointIndices, delta.usedSpawnPointIndices);

            if (_spawnedSlots.Count == 0 && delta.spawnedCount > 0)
            {
                for (var i = 0; i < delta.spawnedCount; i++)
                    _spawnedSlots.Add(i);
            }

            if (_usedSpawnPointIndices.Count == 0 && _spawnedSlots.Count > 0)
                RestoreUsedSpawnPointsFromSpawnedSlots();

            _spawnedCount = _spawnedSlots.Count;
        }
    }

    public void SetId(PropDeltaKey id)
    {
    }

    private int GetSpawnPointIndex(int spawnIndex)
    {
        if (_spawnPoints == null || _spawnPoints.Count == 0)
            return -1;

        var availableSpawnPoints = new List<int>();

        for (var i = 0; i < _spawnPoints.Count; i++)
        {
            if (_spawnPoints[i] != null && !_usedSpawnPointIndices.Contains(i))
                availableSpawnPoints.Add(i);
        }

        if (spawnIndex < 0 || availableSpawnPoints.Count == 0)
            return -1;

        var availableIndex = RandomUtil.Range(0, availableSpawnPoints.Count, _spawnSeed, spawnIndex, 61001);
        return availableSpawnPoints[availableIndex];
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
                ResolveSpawnIngredient(recipe.items[recipeItemIndex], recipeSeedIndex, 0, ingredients);

                for (var i = 0; i < ingredients.Count; i++)
                    spawnItems.Add(ingredients[i]);
            }
        }

        return spawnItems;
    }

    private void ResolveSpawnIngredient(
        IngredientData ingredientData,
        int recipeIndex,
        int salt,
        List<IngredientData> result)
    {
        if (ingredientData == null)
            return;

        var method = ChooseSpawnMethod(ingredientData, recipeIndex, salt);

        if (TryApplySpawnMethod(method, ingredientData, recipeIndex, salt, result))
            return;

        var alternative = method == IngredientSpawnMethod.Crash
            ? IngredientSpawnMethod.Collect
            : IngredientSpawnMethod.Crash;

        if (TryApplySpawnMethod(alternative, ingredientData, recipeIndex, salt, result))
            return;

        result.Add(ingredientData);
    }

    private IngredientSpawnMethod ChooseSpawnMethod(IngredientData ingredientData, int recipeIndex, int salt)
    {
        if (ingredientData == null)
            return IngredientSpawnMethod.Crash;

        var crashChance = Mathf.Max(0f, ingredientData.ChanceToChooseCrash);
        var collectChance = Mathf.Max(0f, ingredientData.ChanceToChooseCollect);
        var totalChance = crashChance + collectChance;

        if (totalChance <= 0f)
            return IngredientSpawnMethod.Crash;

        var value = RandomUtil.Value01(_spawnSeed, recipeIndex, salt, 70001) * totalChance;
        return value < crashChance ? IngredientSpawnMethod.Crash : IngredientSpawnMethod.Collect;
    }

    private bool TryApplySpawnMethod(
        IngredientSpawnMethod method,
        IngredientData ingredientData,
        int recipeIndex,
        int salt,
        List<IngredientData> result)
    {
        if (method == IngredientSpawnMethod.Collect)
            return TryCollectIngredient(ingredientData, recipeIndex, salt, result);

        return TryCrashIngredient(ingredientData, recipeIndex, salt, result);
    }

    private bool TryCrashIngredient(
        IngredientData ingredientData,
        int recipeIndex,
        int salt,
        List<IngredientData> result)
    {
        if (ingredientData == null || ingredientData.From.Count == 0)
            return false;

        if (RandomUtil.Value01(_spawnSeed, recipeIndex, salt, 70002) >= ingredientData.ChanceToCrash)
            return false;

        for (var i = 0; i < ingredientData.From.Count; i++)
        {
            var fromIngredient = ingredientData.From[i];

            for (var count = 0; count < fromIngredient.count; count++)
            {
                var nextSalt = RandomUtil.Hash(salt, i, count);
                ResolveSpawnIngredient(fromIngredient.ingredient, recipeIndex, nextSalt, result);
            }
        }

        return true;
    }

    private bool TryCollectIngredient(
        IngredientData ingredientData,
        int recipeIndex,
        int salt,
        List<IngredientData> result)
    {
        if (ingredientData == null)
            return false;

        if (RandomUtil.Value01(_spawnSeed, recipeIndex, salt, 70003) >= ingredientData.ChanceToCollect)
            return false;

        var candidates = GetCollectCandidates(ingredientData);

        if (candidates.Count == 0)
            return false;

        var candidateIndex = RandomUtil.Range(0, candidates.Count, _spawnSeed, recipeIndex, salt, 70004);
        result.Add(candidates[candidateIndex]);
        return true;
    }

    private static List<IngredientData> GetCollectCandidates(IngredientData ingredientData)
    {
        var candidates = new List<IngredientData>();

        if (ingredientData == null)
            return candidates;

        var pool = IngredientPool.GetPool(ingredientData.BiomeType);

        for (var i = 0; i < pool.Length; i++)
        {
            var candidate = pool[i];

            if (candidate == null || candidate == ingredientData)
                continue;

            for (var fromIndex = 0; fromIndex < candidate.From.Count; fromIndex++)
            {
                if (candidate.From[fromIndex].ingredient != ingredientData)
                    continue;

                candidates.Add(candidate);
                break;
            }
        }

        return candidates;
    }

    private void TrySpawn(int spawnIndex, IngredientData ingredientData)
    {
        if (_spawnedSlots.Contains(spawnIndex))
            return;

        var spawnPointIndex = GetSpawnPointIndex(spawnIndex);

        if (spawnPointIndex < 0 || spawnPointIndex >= _spawnPoints.Count || _spawnPoints[spawnPointIndex] == null)
            return;

        var spawnPoint = _spawnPoints[spawnPointIndex];
        var persistentId = CreatePersistentIngredientId(spawnIndex);

        IngredientPool.SpawnIngredient(
            ingredientData,
            spawnPoint.position,
            spawnPoint.rotation,
            _spawnSeed,
            spawnIndex,
            persistentId
        );

        _spawnedSlots.Add(spawnIndex);
        _usedSpawnPointIndices.Add(spawnPointIndex);
        _spawnedCount = _spawnedSlots.Count;
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    private int CreatePersistentIngredientId(int spawnIndex)
    {
        return Mathf.Max(1, RandomUtil.Hash(_spawnSeed, spawnIndex, 87001) & int.MaxValue);
    }

    private void RestoreUsedSpawnPointsFromSpawnedSlots()
    {
        var slots = ToArray(_spawnedSlots);

        for (var i = 0; i < slots.Length; i++)
        {
            var spawnPointIndex = GetSpawnPointIndex(slots[i]);

            if (spawnPointIndex >= 0)
                _usedSpawnPointIndices.Add(spawnPointIndex);
        }
    }

    private static int CreateSpawnSeed(Building building)
    {
        var id = building != null ? building.ProceduralPropInstanceId : null;

        if (id == null)
            return 0;

        return RandomUtil.Hash(WorldParameters.Seed, id.ChunkIndex.x, id.ChunkIndex.y, id.StableId, 53001);
    }

    [Serializable]
    private struct IngredientSpawnerDelta
    {
        public int spawnedCount;
        public int[] spawnedSlots;
        public int[] usedSpawnPointIndices;
    }

    private static int[] ToArray(HashSet<int> values)
    {
        var result = new int[values.Count];
        values.CopyTo(result);
        Array.Sort(result);
        return result;
    }

    private static void AddRange(HashSet<int> target, int[] source)
    {
        if (target == null || source == null)
            return;

        for (var i = 0; i < source.Length; i++)
            target.Add(source[i]);
    }
}
