using UnityEngine;

public class PersistentWorldObjectAnchor : MonoBehaviour, IPropDeltaHandler
{
    [System.Serializable]
    private struct AnchorDelta
    {
        public int worldObjectId;
    }

    [SerializeField, HideInInspector] private int _worldObjectId;

    public int WorldObjectId => _worldObjectId;
    public bool HasWorldObject => _worldObjectId > 0 && PersistentWorldObjectUtility.Exists(_worldObjectId);

    public PersistentWorldObject RegisterSpawned(GameObject instance, GameObject sourcePrefab)
    {
        var persistent = PersistentWorldObjectUtility.RegisterSpawned(instance, sourcePrefab, _worldObjectId);

        if (persistent != null)
            _worldObjectId = persistent.WorldObjectId;

        return persistent;
    }

    public void ClearWorldObject()
    {
        if (_worldObjectId > 0)
            PersistentWorldObjectUtility.Remove(_worldObjectId);

        _worldObjectId = 0;
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        if (_worldObjectId <= 0)
        {
            deltaJson = null;
            return false;
        }

        deltaJson = JsonUtility.ToJson(new AnchorDelta
        {
            worldObjectId = _worldObjectId
        });
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        if (string.IsNullOrEmpty(deltaJson))
            return;

        var delta = JsonUtility.FromJson<AnchorDelta>(deltaJson);
        _worldObjectId = delta.worldObjectId;
    }
}
