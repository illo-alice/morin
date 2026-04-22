using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class RandomUtil
{
    public static int Hash(params int[] values)
    {
        unchecked
        {
            var hash = 17;

            for (var i = 0; i < values.Length; i++)
                hash = hash * 31 + values[i];

            hash ^= hash << 13;
            hash ^= hash >> 17;
            hash ^= hash << 5;

            return hash;
        }
    }

    public static float Value01(params int[] values)
    {
        unchecked
        {
            var hash = Hash(values);
            return (hash & 0x7fffffff) / (float)int.MaxValue;
        }
    }

    public static int Range(int minInclusive, int maxExclusive, params int[] values)
    {
        if (maxExclusive <= minInclusive)
            return minInclusive;

        var hash = Hash(values) & 0x7fffffff;
        var range = maxExclusive - minInclusive;

        return minInclusive + hash % range;
    }

    public static IEnumerable<T> Mixed<T>(this IEnumerable<T> source, int salt = 0)
    {
        return source
            .Select((value, index) => new
            {
                Value = value,
                Sort = Hash(WorldParameters.Seed, salt, index)
            })
            .OrderBy(item => item.Sort)
            .Select(item => item.Value);
    }

    public static SpiritType GetSpiritType(int chunkX, int chunkY, int propIndex, PropData prop, int biomeRegionId)
    {
        var positionX = (int)(prop.position.x * 1000f);
        var positionY = (int)(prop.position.y * 1000f);
        var spiritIndex = Range(
            0,
            SpiritTypeEnum.Count,
            WorldParameters.Seed,
            chunkX,
            chunkY,
            propIndex,
            positionX,
            positionY,
            biomeRegionId,
            (int)prop.BiomeType
        );

        return SpiritTypeEnum.Values[spiritIndex];
    }

    public static Vector2 InsideCell(int seed, int chunkX, int chunkY, int cellX, int cellY, int propIndex)
    {
        return new Vector2(
            Value01(seed, chunkX, chunkY, cellX, cellY, propIndex, 1),
            Value01(seed, chunkX, chunkY, cellX, cellY, propIndex, 2)
        );
    }
}
