using UnityEngine;

[DisallowMultipleComponent]
public class StructureInstanceData : MonoBehaviour, IStructureRuntimeModule, IStructureDescriptor
{
    [SerializeField] private string _displayName;
    [SerializeField] private string _contentId;
    [SerializeField] private StructureTypeFeature _type;
    [SerializeField] private string _typeId;
    [SerializeField] private BiomeType _biomeType;
    [SerializeField] private int _stableId = -1;
    [SerializeField] private int _regionId = int.MinValue;
    [SerializeField] private int _spawnPriority;
    [SerializeField] private Vector2 _worldPosition;
    [SerializeField] private Vector2Int _chunkId;

    public CMSContent Content { get; private set; }
    public string ContentId => _contentId;
    public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? TypeId : _displayName;
    public StructureTypeFeature Type => _type;
    public string TypeId => string.IsNullOrWhiteSpace(_typeId) ? _type != null ? _type.TypeId : StructureTypeIds.Environment : _typeId;
    public BiomeType BiomeType => _biomeType;
    public int StableId => _stableId;
    public int RegionId => _regionId;
    public int SpawnPriority => _spawnPriority;
    public Vector2 WorldPosition => _worldPosition;
    public Vector2 Position => _worldPosition;
    public Vector2Int ChunkId => _chunkId;
    public Sprite MinimapIcon
    {
        get
        {
            return GetMinimapIcon(Content);
        }
    }

    public void Initialize(StructureContext context)
    {
        var ProceduralSpawnInstance = context.ProceduralSpawnInstance;

        Content = context.Content;
        _contentId = ProceduralSpawnInstance != null ? ProceduralSpawnInstance.ContentId : Content != null ? Content.Id : string.Empty;
        _displayName = TryGetDisplayName(Content, out var displayName) ? displayName : string.Empty;
        _type = context.Type;
        _typeId = context.TypeId;
        _biomeType = context.BiomeType;
        _stableId = context.StableId;
        _regionId = context.RegionId;
        _spawnPriority = ProceduralSpawnInstance != null ? ProceduralSpawnInstance.SpawnPriority : 0;
        _worldPosition = context.Position;
        _chunkId = context.ChunkData != null ? context.ChunkData.index : default;
    }

    public StructureData ToStructureData()
    {
        return new StructureData
        {
            stableId = _stableId,
            contentId = _contentId,
            content = Content,
            type = _type,
            typeId = TypeId,
            spawnPriority = _spawnPriority,
            biomeType = _biomeType,
            biomeRegionId = _regionId,
            position = _worldPosition,
        };
    }

    private static bool TryGetDisplayName(CMSContent content, out string displayName)
    {
        displayName = null;

        if (content == null ||
            !content.TryGet<IContentDisplayFeature>(out var display) ||
            string.IsNullOrWhiteSpace(display.DisplayName))
        {
            return false;
        }

        displayName = display.DisplayName;
        return true;
    }

    private static Sprite GetMinimapIcon(CMSContent content)
    {
        return content != null &&
               content.TryGet<IMinimapIconFeature>(out var icon)
            ? icon.MinimapIcon
            : null;
    }
}
