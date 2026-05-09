using System;
using System.Collections.Generic;
using UnityEngine;

public static class IngredientContent
{
    public static bool TryGet(string contentId, out CMSContent content, out IngredientData ingredient)
    {
        ingredient = null;
        return CMS.TryGet(contentId, out content) && content.TryGet(out ingredient);
    }

    public static CMSContent[] GetBiomeIngredients(BiomeType biomeType)
    {
        var allIngredients = CMS.GetAllWith<IngredientData>();
        var result = new List<CMSContent>();

        for (var i = 0; i < allIngredients.Count; i++)
        {
            var content = allIngredients[i];

            if (content != null &&
                content.TryGet<IngredientData>(out var ingredient) &&
                ingredient.BiomeType == biomeType)
            {
                result.Add(content);
            }
        }

        return result.Count > 0 ? result.ToArray() : Array.Empty<CMSContent>();
    }

    public static IReadOnlyDictionary<BiomeType, CMSContent[]> GetPoolsByBiome()
    {
        var result = new Dictionary<BiomeType, CMSContent[]>();

        for (var i = 0; i < BiomeTypeEnum.Values.Length; i++)
        {
            var biomeType = BiomeTypeEnum.Values[i];
            result[biomeType] = GetBiomeIngredients(biomeType);
        }

        return result;
    }

    public static bool TryGetRandom(BiomeType biomeType, int seed, int index, out CMSContent content, out IngredientData ingredient)
    {
        content = null;
        ingredient = null;
        var pool = GetBiomeIngredients(biomeType);

        if (pool.Length == 0)
            return false;

        content = pool[RandomUtil.Range(0, pool.Length, seed, index)];
        return content.TryGet(out ingredient);
    }

    public static IngredientFlaskHolder GetFlaskPrefabByIndex(int prefabIndex)
    {
        return IngredientPool.GetFlaskPrefabByIndex(prefabIndex);
    }

    public static PersistentWorldObject Spawn(
        CMSContent content,
        Vector3 position,
        Quaternion rotation,
        int seed,
        int index,
        int preferredPersistentId = 0)
    {
        return IngredientPool.SpawnIngredient(content, position, rotation, seed, index, preferredPersistentId);
    }
}
