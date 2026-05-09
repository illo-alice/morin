using System;
using System.Collections.Generic;

public static class PropDeltaStore
{
    private static readonly Dictionary<PropDeltaKey, string> DeltasByKey = new();

    public static void Set(PropDeltaKey key, string deltaJson)
    {
        if (string.IsNullOrEmpty(deltaJson))
        {
            DeltasByKey.Remove(key);
            return;
        }

        DeltasByKey[key] = deltaJson;
    }

    public static bool TryGet(PropDeltaKey key, out string deltaJson)
    {
        return DeltasByKey.TryGetValue(key, out deltaJson);
    }

    public static void Remove(PropDeltaKey key)
    {
        DeltasByKey.Remove(key);
    }

    public static void Clear()
    {
        DeltasByKey.Clear();
    }
}

public readonly struct PropDeltaKey : IEquatable<PropDeltaKey>
{
    public readonly int chunkX;
    public readonly int chunkY;
    public readonly int propStableId;
    public readonly int objectId;
    public readonly int handlerTypeId;

    public PropDeltaKey(int chunkX, int chunkY, int propStableId, int objectId, int handlerTypeId)
    {
        this.chunkX = chunkX;
        this.chunkY = chunkY;
        this.propStableId = propStableId;
        this.objectId = objectId;
        this.handlerTypeId = handlerTypeId;
    }

    public bool Equals(PropDeltaKey other)
    {
        return chunkX == other.chunkX &&
               chunkY == other.chunkY &&
               propStableId == other.propStableId &&
               objectId == other.objectId &&
               handlerTypeId == other.handlerTypeId;
    }

    public override bool Equals(object obj)
    {
        return obj is PropDeltaKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return RandomUtil.Hash(chunkX, chunkY, propStableId, objectId, handlerTypeId);
    }
}
