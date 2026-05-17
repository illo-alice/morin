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

    public static PropDeltaStoreSaveData CaptureSaveData()
    {
        var data = new PropDeltaStoreSaveData
        {
            entries = new List<PropDeltaStoreSaveEntry>(DeltasByKey.Count)
        };

        foreach (var pair in DeltasByKey)
        {
            data.entries.Add(new PropDeltaStoreSaveEntry
            {
                chunkX = pair.Key.chunkX,
                chunkY = pair.Key.chunkY,
                propStableId = pair.Key.propStableId,
                objectId = pair.Key.objectId,
                handlerTypeId = pair.Key.handlerTypeId,
                json = pair.Value
            });
        }

        return data;
    }

    public static void RestoreSaveData(PropDeltaStoreSaveData data)
    {
        DeltasByKey.Clear();

        if (data?.entries == null)
            return;

        for (var i = 0; i < data.entries.Count; i++)
        {
            var entry = data.entries[i];

            if (string.IsNullOrEmpty(entry.json))
                continue;

            DeltasByKey[new PropDeltaKey(
                entry.chunkX,
                entry.chunkY,
                entry.propStableId,
                entry.objectId,
                entry.handlerTypeId
            )] = entry.json;
        }
    }
}

[Serializable]
public sealed class PropDeltaStoreSaveData
{
    public List<PropDeltaStoreSaveEntry> entries = new();
}

[Serializable]
public sealed class PropDeltaStoreSaveEntry
{
    public int chunkX;
    public int chunkY;
    public int propStableId;
    public int objectId;
    public int handlerTypeId;
    public string json;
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
