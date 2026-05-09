using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class RandomUtil
{
    public static int Hash(params int[] values)
    {
        unchecked
        {
            var hash = 0x9E3779B1u + (uint)(values != null ? values.Length : 0) * 0x85EBCA77u;

            if (values != null)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    var value = (uint)values[i] * 0xC2B2AE3Du;
                    value = RotateLeft(value, 17) * 0x27D4EB2Fu;

                    hash ^= value;
                    hash = RotateLeft(hash, 17) * 0x9E3779B1u + 0x85EBCA77u;
                }
            }

            hash ^= hash >> 15;
            hash *= 0x85EBCA77u;
            hash ^= hash >> 13;
            hash *= 0xC2B2AE3Du;
            hash ^= hash >> 16;

            return (int)hash;
        }
    }

    public static int HashString(string value)
    {
        var hash = 17;

        if (string.IsNullOrEmpty(value))
            return hash;

        for (var i = 0; i < value.Length; i++)
            hash = Hash(hash, value[i]);

        return hash & int.MaxValue;
    }

    public static float Value01(params int[] values)
    {
        unchecked
        {
            var hash = (uint)Hash(values);
            return (float)(hash / ((double)uint.MaxValue + 1d));
        }
    }

    public static int Range(int minInclusive, int maxExclusive, params int[] values)
    {
        if (maxExclusive <= minInclusive)
            return minInclusive;

        var hash = (uint)Hash(values);
        var range = maxExclusive - minInclusive;

        return minInclusive + (int)(hash % (uint)range);
    }

    private static uint RotateLeft(uint value, int count)
    {
        return (value << count) | (value >> (32 - count));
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
    
    public static Queue<T> MixedQueue<T>(this IEnumerable<T> source, int salt = 0)
    {
        return new Queue<T>(source.Mixed(salt));
    }

    public static SpiritType GetSpiritType(int chunkX, int chunkY, int propIndex, ProceduralSpawnInstance prop, int biomeRegionId)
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
