using UnityEngine;

public class ProceduralPropInstanceId : MonoBehaviour
{
    [SerializeField, HideInInspector] private Vector2Int _chunkIndex;
    [SerializeField, HideInInspector] private int _stableId;

    public Vector2Int ChunkIndex => _chunkIndex;
    public int StableId => _stableId;

    internal void Initialize(Vector2Int chunkIndex, int stableId)
    {
        _chunkIndex = chunkIndex;
        _stableId = stableId;
    }
}
