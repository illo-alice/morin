using System;
using System.Collections.Generic;
using UnityEngine;

public static class PersistentWorldObjectUtility
{
    private static readonly Dictionary<int, PersistentWorldObjectRecord> RecordsById = new();
    private static readonly Dictionary<Vector2Int, HashSet<int>> RecordIdsByChunk = new();
    private static readonly Dictionary<Vector2Int, Transform> LoadedRootsByChunk = new();
    private static readonly Dictionary<int, PersistentWorldObject> LiveObjectsById = new();

    private static int _nextWorldObjectId = 1;

    public static void Clear()
    {
        RecordsById.Clear();
        RecordIdsByChunk.Clear();
        LoadedRootsByChunk.Clear();
        LiveObjectsById.Clear();
        _nextWorldObjectId = 1;
    }

    public static PersistentWorldObjectStoreSaveData CaptureSaveData()
    {
        SaveLiveObjects();

        var data = new PersistentWorldObjectStoreSaveData
        {
            nextWorldObjectId = _nextWorldObjectId,
            records = new List<PersistentWorldObjectSaveRecord>(RecordsById.Count)
        };

        foreach (var pair in RecordsById)
        {
            var record = pair.Value;
            var prefabId = PersistentWorldObjectPrefabRegistry.GetId(record.sourcePrefab);

            if (string.IsNullOrEmpty(prefabId))
                continue;

            data.records.Add(new PersistentWorldObjectSaveRecord
            {
                worldObjectId = record.worldObjectId,
                sourcePrefabId = prefabId,
                position = record.position,
                rotation = record.rotation,
                localScale = record.localScale,
                chunkIndex = record.chunkIndex,
                handlerStates = CreateHandlerStateEntries(record.handlerStateByTypeId)
            });
        }

        return data;
    }

    public static void RestoreSaveData(PersistentWorldObjectStoreSaveData data)
    {
        RecordsById.Clear();
        RecordIdsByChunk.Clear();
        LiveObjectsById.Clear();
        _nextWorldObjectId = Mathf.Max(1, data?.nextWorldObjectId ?? 1);

        if (data?.records == null)
            return;

        for (var i = 0; i < data.records.Count; i++)
        {
            var savedRecord = data.records[i];

            if (!PersistentWorldObjectPrefabRegistry.TryGetPrefab(savedRecord.sourcePrefabId, out var sourcePrefab))
            {
                Debug.LogWarning($"Missing persistent world prefab id '{savedRecord.sourcePrefabId}'. Add it to {nameof(PersistentWorldObjectPrefabRegistry)}.");
                continue;
            }

            UpsertRecord(new PersistentWorldObjectRecord(
                savedRecord.worldObjectId,
                sourcePrefab,
                savedRecord.position,
                savedRecord.rotation,
                savedRecord.localScale,
                savedRecord.chunkIndex,
                CreateHandlerStateDictionary(savedRecord.handlerStates)
            ));
        }
    }

    public static PersistentWorldObject Spawn(
        GameObject sourcePrefab,
        Vector3 position,
        Quaternion rotation,
        int preferredId = 0)
    {
        var instance = UnityEngine.Object.Instantiate(sourcePrefab, position, rotation);
        return RegisterSpawned(instance, sourcePrefab, preferredId);
    }

    public static PersistentWorldObject RegisterSpawned(
        GameObject instance,
        GameObject sourcePrefab,
        int preferredId = 0)
    {
        if (instance == null)
            return null;

        var persistent = instance.GetComponent<PersistentWorldObject>();

        if (persistent == null)
            persistent = instance.AddComponent<PersistentWorldObject>();

        PersistentWorldObjectPrefabRegistry.RegisterPrefab(sourcePrefab);

        var worldObjectId = preferredId > 0 ? preferredId : AllocateWorldObjectId();
        persistent.Initialize(worldObjectId, sourcePrefab);
        RegisterLive(persistent);
        AttachToLoadedChunkRootIfAvailable(persistent);
        Save(persistent);
        return persistent;
    }

    public static void RegisterLoadedChunkRoot(Vector2Int chunkIndex, Transform root)
    {
        if (root == null || !WorldParameters.IsInitialized)
            return;

        LoadedRootsByChunk[chunkIndex] = root;
        SpawnStoredObjectsForChunk(chunkIndex, root);
    }

    public static void UnregisterLoadedChunkRoot(Vector2Int chunkIndex, Transform root)
    {
        if (!WorldParameters.IsInitialized)
            return;

        if (root != null)
            SaveAndDespawnChunkObjects(chunkIndex, root);

        LoadedRootsByChunk.Remove(chunkIndex);
    }

    public static void Save(PersistentWorldObject persistent)
    {
        if (persistent == null || !WorldParameters.IsInitialized || !persistent.CanPersist)
            return;

        RegisterLive(persistent);
        var chunkIndex = GetChunkIndex(persistent.transform.position);
        persistent.SyncCurrentChunkIndex(chunkIndex);
        var handlerStates = CaptureHandlerStates(persistent.gameObject);
        var record = new PersistentWorldObjectRecord(
            persistent.WorldObjectId,
            persistent.SourcePrefab,
            persistent.transform.position,
            persistent.transform.rotation,
            persistent.transform.localScale,
            chunkIndex,
            handlerStates
        );

        UpsertRecord(record);
    }

    public static void UpdateTrackedChunk(PersistentWorldObject persistent)
    {
        if (persistent == null || !WorldParameters.IsInitialized || !persistent.CanPersist)
            return;

        RegisterLive(persistent);
        var currentChunkIndex = GetChunkIndex(persistent.transform.position);

        if (currentChunkIndex == persistent.GetCurrentChunkIndex())
            return;

        AttachToLoadedChunkRootIfAvailable(persistent);

        Save(persistent);
    }

    public static void Remove(int worldObjectId)
    {
        if (worldObjectId <= 0 || !RecordsById.TryGetValue(worldObjectId, out var record))
            return;

        RecordsById.Remove(worldObjectId);

        if (RecordIdsByChunk.TryGetValue(record.chunkIndex, out var ids))
        {
            ids.Remove(worldObjectId);

            if (ids.Count == 0)
                RecordIdsByChunk.Remove(record.chunkIndex);
        }
    }

    public static bool Exists(int worldObjectId)
    {
        return worldObjectId > 0 &&
               RecordsById.TryGetValue(worldObjectId, out var record) &&
               record.sourcePrefab != null;
    }

    public static void UnregisterLive(PersistentWorldObject persistent)
    {
        if (persistent == null || persistent.WorldObjectId <= 0)
            return;

        if (LiveObjectsById.TryGetValue(persistent.WorldObjectId, out var current) && current == persistent)
            LiveObjectsById.Remove(persistent.WorldObjectId);
    }

    private static void SaveLiveObjects()
    {
        var liveObjects = new List<PersistentWorldObject>(LiveObjectsById.Values);

        for (var i = 0; i < liveObjects.Count; i++)
            Save(liveObjects[i]);
    }

    private static void SaveAndDespawnChunkObjects(Vector2Int sourceChunkIndex, Transform root)
    {
        var objects = root.GetComponentsInChildren<PersistentWorldObject>(true);

        for (var i = 0; i < objects.Length; i++)
        {
            var persistent = objects[i];

            if (persistent == null)
                continue;

            var targetChunkIndex = GetChunkIndex(persistent.transform.position);

            if (targetChunkIndex != sourceChunkIndex &&
                LoadedRootsByChunk.TryGetValue(targetChunkIndex, out var targetRoot) &&
                targetRoot != null)
            {
                persistent.transform.SetParent(targetRoot, true);
                Save(persistent);
                continue;
            }

            Save(persistent);
            persistent.SkipNextDestroySave();
            UnregisterLive(persistent);
            UnityEngine.Object.Destroy(persistent.gameObject);
        }
    }

    private static void SpawnStoredObjectsForChunk(Vector2Int chunkIndex, Transform root)
    {
        if (!RecordIdsByChunk.TryGetValue(chunkIndex, out var ids) || ids.Count == 0)
            return;

        var idsSnapshot = new List<int>(ids);

        for (var i = 0; i < idsSnapshot.Count; i++)
        {
            var worldObjectId = idsSnapshot[i];

            if (!RecordsById.TryGetValue(worldObjectId, out var record))
                continue;

            if (record.sourcePrefab == null)
            {
                Remove(worldObjectId);
                continue;
            }

            if (LiveObjectsById.TryGetValue(worldObjectId, out var loadedPersistent) &&
                loadedPersistent != null)
            {
                if (loadedPersistent.transform.parent != root)
                    loadedPersistent.transform.SetParent(root, true);

                loadedPersistent.SyncCurrentChunkIndex(chunkIndex);
                continue;
            }

            var instance = UnityEngine.Object.Instantiate(
                record.sourcePrefab,
                record.position,
                record.rotation,
                root
            );
            instance.transform.localScale = record.localScale;
            var persistent = instance.GetComponent<PersistentWorldObject>();

            if (persistent == null)
                persistent = instance.AddComponent<PersistentWorldObject>();

            persistent.Initialize(record.worldObjectId, record.sourcePrefab);
            RegisterLive(persistent);
            ApplyHandlerStates(instance, record);
        }
    }

    private static void RegisterLive(PersistentWorldObject persistent)
    {
        if (persistent == null || persistent.WorldObjectId <= 0)
            return;

        LiveObjectsById[persistent.WorldObjectId] = persistent;
    }

    private static void AttachToLoadedChunkRootIfAvailable(PersistentWorldObject persistent)
    {
        var chunkIndex = GetChunkIndex(persistent.transform.position);

        if (!LoadedRootsByChunk.TryGetValue(chunkIndex, out var targetRoot) ||
            targetRoot == null ||
            persistent.transform.parent == targetRoot)
        {
            return;
        }

        persistent.transform.SetParent(targetRoot, true);
    }

    private static Dictionary<int, string> CaptureHandlerStates(GameObject target)
    {
        var result = new Dictionary<int, string>();
        var behaviours = target.GetComponents<MonoBehaviour>();

        for (var i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is not IWorldObjectStateHandler handler)
                continue;

            var handlerTypeId = HashString(behaviours[i].GetType().FullName ?? behaviours[i].GetType().Name);

            if (handler.TryCaptureState(out var stateJson))
                result[handlerTypeId] = stateJson;
        }

        return result;
    }

    private static void ApplyHandlerStates(GameObject target, PersistentWorldObjectRecord record)
    {
        if (record.handlerStateByTypeId == null || record.handlerStateByTypeId.Count == 0)
            return;

        var behaviours = target.GetComponents<MonoBehaviour>();

        for (var i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is not IWorldObjectStateHandler handler)
                continue;

            var handlerTypeId = HashString(behaviours[i].GetType().FullName ?? behaviours[i].GetType().Name);

            if (record.handlerStateByTypeId.TryGetValue(handlerTypeId, out var stateJson))
                handler.ApplyState(stateJson);
        }
    }

    private static void UpsertRecord(PersistentWorldObjectRecord record)
    {
        if (RecordsById.TryGetValue(record.worldObjectId, out var previousRecord) &&
            RecordIdsByChunk.TryGetValue(previousRecord.chunkIndex, out var previousChunkIds))
        {
            previousChunkIds.Remove(record.worldObjectId);

            if (previousChunkIds.Count == 0)
                RecordIdsByChunk.Remove(previousRecord.chunkIndex);
        }

        RecordsById[record.worldObjectId] = record;

        if (!RecordIdsByChunk.TryGetValue(record.chunkIndex, out var currentChunkIds))
        {
            currentChunkIds = new HashSet<int>();
            RecordIdsByChunk[record.chunkIndex] = currentChunkIds;
        }

        currentChunkIds.Add(record.worldObjectId);
    }

    private static int AllocateWorldObjectId()
    {
        while (RecordsById.ContainsKey(_nextWorldObjectId))
            _nextWorldObjectId++;

        return _nextWorldObjectId++;
    }

    private static Vector2Int GetChunkIndex(Vector3 position)
    {
        return ChunkUtil.PointToChunkIndex(new Vector2(position.x, position.z));
    }

    private static int HashString(string value)
    {
        var hash = 17;

        if (string.IsNullOrEmpty(value))
            return hash;

        for (var i = 0; i < value.Length; i++)
            hash = RandomUtil.Hash(hash, value[i]);

        return hash & int.MaxValue;
    }

    private static List<PersistentWorldObjectHandlerState> CreateHandlerStateEntries(Dictionary<int, string> states)
    {
        var result = new List<PersistentWorldObjectHandlerState>();

        if (states == null)
            return result;

        foreach (var pair in states)
        {
            result.Add(new PersistentWorldObjectHandlerState
            {
                handlerTypeId = pair.Key,
                json = pair.Value
            });
        }

        return result;
    }

    private static Dictionary<int, string> CreateHandlerStateDictionary(List<PersistentWorldObjectHandlerState> states)
    {
        var result = new Dictionary<int, string>();

        if (states == null)
            return result;

        for (var i = 0; i < states.Count; i++)
        {
            var state = states[i];

            if (!string.IsNullOrEmpty(state.json))
                result[state.handlerTypeId] = state.json;
        }

        return result;
    }

    private sealed class PersistentWorldObjectRecord
    {
        public readonly int worldObjectId;
        public readonly GameObject sourcePrefab;
        public readonly Vector3 position;
        public readonly Quaternion rotation;
        public readonly Vector3 localScale;
        public readonly Vector2Int chunkIndex;
        public readonly Dictionary<int, string> handlerStateByTypeId;

        public PersistentWorldObjectRecord(
            int worldObjectId,
            GameObject sourcePrefab,
            Vector3 position,
            Quaternion rotation,
            Vector3 localScale,
            Vector2Int chunkIndex,
            Dictionary<int, string> handlerStateByTypeId)
        {
            this.worldObjectId = worldObjectId;
            this.sourcePrefab = sourcePrefab;
            this.position = position;
            this.rotation = rotation;
            this.localScale = localScale;
            this.chunkIndex = chunkIndex;
            this.handlerStateByTypeId = handlerStateByTypeId ?? new Dictionary<int, string>();
        }
    }
}

[Serializable]
public sealed class PersistentWorldObjectStoreSaveData
{
    public int nextWorldObjectId;
    public List<PersistentWorldObjectSaveRecord> records = new();
}

[Serializable]
public sealed class PersistentWorldObjectSaveRecord
{
    public int worldObjectId;
    public string sourcePrefabId;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 localScale;
    public Vector2Int chunkIndex;
    public List<PersistentWorldObjectHandlerState> handlerStates = new();
}

[Serializable]
public sealed class PersistentWorldObjectHandlerState
{
    public int handlerTypeId;
    public string json;
}
