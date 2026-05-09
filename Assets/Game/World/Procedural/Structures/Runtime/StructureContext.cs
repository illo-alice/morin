using UnityEngine;

public readonly struct StructureContext
{
    public StructureContext(GameObject instance, ProceduralSpawnInstance proceduralSpawnInstance, ChunkData chunkData)
    {
        Instance = instance;
        ProceduralSpawnInstance = proceduralSpawnInstance;
        ChunkData = chunkData;
        Content = proceduralSpawnInstance?.Content;
        StableId = proceduralSpawnInstance != null ? proceduralSpawnInstance.stableId : -1;
        Type = proceduralSpawnInstance?.StructureType;
        TypeId = proceduralSpawnInstance != null ? proceduralSpawnInstance.TypeId : StructureTypeIds.Environment;
        BiomeType = proceduralSpawnInstance != null ? proceduralSpawnInstance.BiomeType : default;
        Position = proceduralSpawnInstance != null ? proceduralSpawnInstance.position : default;
        RegionId = proceduralSpawnInstance != null ? BiomeUtil.GetRegionIdByPoint(proceduralSpawnInstance.position) : int.MinValue;
    }

    public GameObject Instance { get; }
    public ProceduralSpawnInstance ProceduralSpawnInstance { get; }
    public ChunkData ChunkData { get; }
    public CMSContent Content { get; }
    public int StableId { get; }
    public StructureTypeFeature Type { get; }
    public string TypeId { get; }
    public BiomeType BiomeType { get; }
    public Vector2 Position { get; }
    public int RegionId { get; }
}
