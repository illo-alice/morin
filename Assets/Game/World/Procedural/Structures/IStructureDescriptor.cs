using UnityEngine;

public interface IStructureDescriptor
{
    int StableId { get; }
    string ContentId { get; }
    string DisplayName { get; }
    StructureTypeFeature Type { get; }
    string TypeId { get; }
    BiomeType BiomeType { get; }
    int RegionId { get; }
    Vector2 Position { get; }
    Sprite MinimapIcon { get; }
}
