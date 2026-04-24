using UnityEngine;

public class TestSpawner : MonoBehaviour
{
    [SerializeField] private PersistentWorldObjectAnchor _anchor;
    [SerializeField] private GameObject _prefab;

    private void Start()
    {
        if (_anchor == null || _prefab == null || _anchor.HasWorldObject)
            return;

        var instance = Instantiate(_prefab, _anchor.transform.position, Quaternion.identity);
        _anchor.RegisterSpawned(instance, _prefab);
    }
}
