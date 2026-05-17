using System.Collections.Generic;
using UnityEngine;

public sealed class PersistentWorldObjectPrefabRegistry : MonoBehaviour
{
    [SerializeField] private GameObject[] _prefabs;

    private static readonly Dictionary<string, GameObject> PrefabsById = new();
    private static readonly Dictionary<GameObject, string> IdsByPrefab = new();

    private void Awake()
    {
        RegisterPrefabs(_prefabs);
    }

    public static void RegisterSceneRegistries()
    {
        var registries = FindObjectsByType<PersistentWorldObjectPrefabRegistry>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (var i = 0; i < registries.Length; i++)
            RegisterPrefabs(registries[i]._prefabs);

        var flaskPrefabs = IngredientPool.FlaskPrefabs;

        if (flaskPrefabs == null)
            return;

        for (var i = 0; i < flaskPrefabs.Count; i++)
            if (flaskPrefabs[i] != null)
                RegisterPrefab(flaskPrefabs[i].gameObject);
    }

    public static void RegisterPrefab(GameObject prefab)
    {
        var id = GetOrCreateId(prefab);

        if (string.IsNullOrEmpty(id))
            return;

        PrefabsById[id] = prefab;
        IdsByPrefab[prefab] = id;
    }

    public static string GetId(GameObject prefab)
    {
        if (prefab == null)
            return null;

        if (IdsByPrefab.TryGetValue(prefab, out var id))
            return id;

        RegisterPrefab(prefab);
        return IdsByPrefab.TryGetValue(prefab, out id) ? id : null;
    }

    public static bool TryGetPrefab(string id, out GameObject prefab)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            prefab = null;
            return false;
        }

        RegisterSceneRegistries();
        return PrefabsById.TryGetValue(id, out prefab) && prefab != null;
    }

    private static void RegisterPrefabs(GameObject[] prefabs)
    {
        if (prefabs == null)
            return;

        for (var i = 0; i < prefabs.Length; i++)
            RegisterPrefab(prefabs[i]);
    }

    private static string GetOrCreateId(GameObject prefab)
    {
        if (prefab == null)
            return null;

        var prefabId = prefab.GetComponent<PersistentWorldObjectPrefabId>();

        if (prefabId != null && !string.IsNullOrWhiteSpace(prefabId.Id))
            return prefabId.Id;

        return prefab.name;
    }
}
