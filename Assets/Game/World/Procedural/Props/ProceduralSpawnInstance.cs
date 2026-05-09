using UnityEngine;

public sealed class ProceduralSpawnInstance
{
    public ProceduralSpawnInstance(
        CMSContent content,
        ProceduralSpawnFeature spawn,
        Vector2 position,
        int stableId,
        BiomeType biomeType)
    {
        Content = content;
        Spawn = spawn;
        this.position = position;
        this.stableId = stableId;
        BiomeType = biomeType;
    }

    public CMSContent Content { get; }
    public ProceduralSpawnFeature Spawn { get; }
    public StructureTypeFeature StructureType => Content != null ? Content.Get<StructureTypeFeature>() : null;
    public string TypeId => StructureType != null ? StructureType.TypeId : StructureTypeIds.Environment;
    public BiomeType BiomeType { get; }
    public GameObject Prefab => Spawn != null ? Spawn.Prefab : null;
    public int Radius => Spawn != null ? Spawn.Radius : 0;
    public float Density => Spawn != null ? Spawn.Density : 0f;
    public string ContentId => Content != null ? Content.Id : TypeId;
    public int SpawnPriority => Spawn != null ? Spawn.SpawnPriority : 0;
    public bool IsStructure => StructureType != null && StructureType.IsStructure;
    public bool IsGoalStructure => Content != null &&
                                   (Content.Has<FurnaceFeature>() ||
                                    Content.Has<CageFeature>() ||
                                    Content.Has<FunnelFeature>());
    public bool IsBuilding => Content != null && Content.Has<BuildingFeature>();

    public Vector2 position { get; }
    public int stableId { get; }

    public ProceduralSpawnInstance CloneAt(Vector2 newPosition)
    {
        return CloneAt(newPosition, stableId);
    }

    public ProceduralSpawnInstance CloneAt(Vector2 newPosition, int newStableId)
    {
        return CloneAt(newPosition, newStableId, BiomeType);
    }

    public ProceduralSpawnInstance CloneAt(Vector2 newPosition, int newStableId, BiomeType biomeType)
    {
        return new ProceduralSpawnInstance(Content, Spawn, newPosition, newStableId, biomeType);
    }

    public bool AllowsBiome(BiomeType biomeType)
    {
        return Spawn != null && Spawn.AllowsBiome(biomeType);
    }

    public static ProceduralSpawnInstance CreateRuntime(
        CMSContent content,
        ProceduralSpawnFeature spawn,
        Vector2 position,
        int stableId)
    {
        return spawn == null ? null : new ProceduralSpawnInstance(content, spawn, position, stableId, spawn.PrimaryBiome);
    }

    public static ProceduralSpawnInstance CreateRuntime(
        CMSContent content,
        ProceduralSpawnFeature spawn,
        Vector2 position,
        int stableId,
        BiomeType biomeType)
    {
        return spawn == null ? null : new ProceduralSpawnInstance(content, spawn, position, stableId, biomeType);
    }
}
