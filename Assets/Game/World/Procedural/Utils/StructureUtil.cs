using System.Collections.Generic;
using UnityEngine;

public static class StructureUtil
{
    public static List<StructureData> GetStructuresByChunkId(Vector2Int chunkId)
    {
        return GetStructuresByChunkId(chunkId.x, chunkId.y);
    }

    public static List<StructureData> GetStructuresByChunkId(int x, int y)
    {
        var result = new List<StructureData>();
        var props = ChunkUtil.GetPropsByChunkId(x, y);

        for (var propIndex = 0; propIndex < props.Length; propIndex++)
        {
            if (props[propIndex].IsStructure && !props[propIndex].IsBuilding)
                result.Add(CreateStructureData(props[propIndex]));
        }

        return result;
    }

    public static StructureData CreateStructureData(ProceduralSpawnInstance prop)
    {
        return new StructureData
        {
            stableId = prop.stableId,
            contentId = prop.ContentId,
            content = prop.Content,
            type = prop.StructureType,
            typeId = prop.TypeId,
            spawnPriority = prop.SpawnPriority,
            biomeType = prop.BiomeType,
            biomeRegionId = BiomeUtil.GetRegionIdByPoint(prop.position),
            position = prop.position,
        };
    }
}
