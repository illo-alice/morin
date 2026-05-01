using UnityEngine;

[DisallowMultipleComponent]
public class PersistentWorldObject : MonoBehaviour
{
    [SerializeField, HideInInspector] private int _worldObjectId;
    [SerializeField] private GameObject _sourcePrefab;

    private bool _skipSaveOnDestroy;
    private bool _removedFromPersistence;
    private Vector2Int _currentChunkIndex;
    private bool _hasChunkIndex;

    public int WorldObjectId => _worldObjectId;
    public GameObject SourcePrefab => _sourcePrefab;
    public bool CanPersist => _worldObjectId > 0 && _sourcePrefab != null && !_removedFromPersistence;

    internal void Initialize(int worldObjectId, GameObject sourcePrefab)
    {
        if (worldObjectId > 0)
            _worldObjectId = worldObjectId;

        if (sourcePrefab != null)
            _sourcePrefab = sourcePrefab;

        RefreshCurrentChunkIndex();
    }

    internal void SkipNextDestroySave()
    {
        _skipSaveOnDestroy = true;
    }

    public void RemoveFromPersistence()
    {
        _removedFromPersistence = true;
        PersistentWorldObjectUtility.Remove(WorldObjectId);
    }

    internal Vector2Int GetCurrentChunkIndex()
    {
        if (!_hasChunkIndex)
            RefreshCurrentChunkIndex();

        return _currentChunkIndex;
    }

    internal void SyncCurrentChunkIndex(Vector2Int chunkIndex)
    {
        _currentChunkIndex = chunkIndex;
        _hasChunkIndex = true;
    }

    private void FixedUpdate()
    {
        if (!Application.isPlaying || !WorldParameters.IsInitialized || !CanPersist)
            return;

        PersistentWorldObjectUtility.UpdateTrackedChunk(this);
    }

    private void OnDestroy()
    {
        if (!Application.isPlaying)
            return;

        PersistentWorldObjectUtility.UnregisterLive(this);

        if (_skipSaveOnDestroy || !WorldParameters.IsInitialized || !CanPersist)
            return;

        PersistentWorldObjectUtility.Save(this);
    }

    private void RefreshCurrentChunkIndex()
    {
        if (!WorldParameters.IsInitialized)
            return;

        _currentChunkIndex = ChunkUtil.PointToChunkIndex(new Vector2(transform.position.x, transform.position.z));
        _hasChunkIndex = true;
    }
}
