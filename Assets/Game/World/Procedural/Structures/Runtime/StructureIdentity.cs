using UnityEngine;

[DisallowMultipleComponent]
public class StructureIdentity : MonoBehaviour, IStructureRuntimeModule
{
    [SerializeField] private string _contentId;
    [SerializeField] private StructureTypeFeature _type;
    [SerializeField] private string _typeId;
    [SerializeField] private BiomeType _biomeType;
    [SerializeField] private int _stableId = -1;
    [SerializeField] private int _regionId = int.MinValue;

    public string ContentId => _contentId;
    public StructureTypeFeature Type => _type;
    public string TypeId => _typeId;
    public BiomeType BiomeType => _biomeType;
    public int StableId => _stableId;
    public int RegionId => _regionId;
    public CMSContent Content { get; private set; }

    public void Initialize(StructureContext context)
    {
        Content = context.Content;
        _contentId = context.Content != null ? context.Content.Id : context.ProceduralSpawnInstance?.ContentId;
        _type = context.Type;
        _typeId = context.TypeId;
        _biomeType = context.BiomeType;
        _stableId = context.StableId;
        _regionId = context.RegionId;
    }
}
