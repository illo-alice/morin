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
            if (PropTypeUtil.IsGoalStructureType(props[propIndex].PropType))
                result.Add(CreateStructureData(props[propIndex]));
        }

        return result;
    }

    private static StructureData CreateStructureData(PropData prop)
    {
        return new StructureData
        {
            stableId = prop.stableId,
            propType = prop.PropType,
            biomeType = prop.BiomeType,
            biomeRegionId = BiomeUtil.GetRegionIdByPoint(prop.position),
            position = prop.position,
        };
    }
}
