using System;
using UnityEngine;

public static class ProceduralPropDeltaUtility
{
    public static void InitializePropInstance(GameObject propInstance, Vector2Int chunkIndex, int stableId)
    {
        if (propInstance == null)
            return;

        var instanceId = propInstance.GetComponent<ProceduralPropInstanceId>();

        if (instanceId == null)
            instanceId = propInstance.AddComponent<ProceduralPropInstanceId>();

        instanceId.Initialize(chunkIndex, stableId);

        var structureInfos = propInstance.GetComponentsInChildren<EnergyStructureInfo>(true);
        for (var i = 0; i < structureInfos.Length; i++)
            structureInfos[i].Refresh();

        var deltaIds = propInstance.GetComponentsInChildren<PropDeltaId>(true);

        for (var i = 0; i < deltaIds.Length; i++)
        {
            var deltaId = deltaIds[i];

            if (!deltaId.HasAssignedId)
            {
                Debug.LogWarning(
                    $"{nameof(PropDeltaId)} on '{deltaId.name}' inside '{propInstance.name}' has no assigned id. " +
                    $"Add {nameof(ProceduralPropDeltaRoot)} to the prop prefab root to generate stable ids.",
                    deltaId
                );
                continue;
            }

            ApplyStoredDeltas(instanceId, deltaId);
        }
    }

    public static void SaveAllUnder(Transform root)
    {
        if (root == null)
            return;

        var instanceIds = root.GetComponentsInChildren<ProceduralPropInstanceId>(true);

        for (var i = 0; i < instanceIds.Length; i++)
            SaveAllForInstance(instanceIds[i]);
    }

    public static void SaveFor(GameObject target)
    {
        if (!TryGetContext(target, out var instanceId, out var deltaId))
            return;

        SaveHandlers(instanceId, deltaId);
    }

    private static void SaveAllForInstance(ProceduralPropInstanceId instanceId)
    {
        if (instanceId == null)
            return;

        var deltaIds = instanceId.GetComponentsInChildren<PropDeltaId>(true);

        for (var i = 0; i < deltaIds.Length; i++)
            SaveHandlers(instanceId, deltaIds[i]);
    }

    private static void SaveHandlers(ProceduralPropInstanceId instanceId, PropDeltaId deltaId)
    {
        var behaviours = deltaId.GetComponents<MonoBehaviour>();

        for (var i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is not IPropDeltaHandler handler)
                continue;

            var key = CreateKey(instanceId, deltaId, behaviours[i].GetType());
            handler.SetId(key);

            if (handler.TryCaptureDelta(out var deltaJson))
                PropDeltaStore.Set(key, deltaJson);
            else
                PropDeltaStore.Remove(key);
        }
    }

    private static void ApplyStoredDeltas(ProceduralPropInstanceId instanceId, PropDeltaId deltaId)
    {
        var behaviours = deltaId.GetComponents<MonoBehaviour>();

        for (var i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is not IPropDeltaHandler handler)
                continue;

            var key = CreateKey(instanceId, deltaId, behaviours[i].GetType());
            handler.SetId(key);

            if (PropDeltaStore.TryGet(key, out var deltaJson))
                handler.ApplyDelta(deltaJson);
        }
    }

    private static PropDeltaKey CreateKey(ProceduralPropInstanceId instanceId, PropDeltaId deltaId, Type handlerType)
    {
        return new PropDeltaKey(
            instanceId.ChunkIndex.x,
            instanceId.ChunkIndex.y,
            instanceId.StableId,
            deltaId.Id,
            HashString(handlerType.FullName ?? handlerType.Name)
        );
    }

    private static bool TryGetContext(GameObject target, out ProceduralPropInstanceId instanceId, out PropDeltaId deltaId)
    {
        instanceId = target != null ? target.GetComponentInParent<ProceduralPropInstanceId>() : null;
        deltaId = target != null ? target.GetComponent<PropDeltaId>() : null;
        return instanceId != null && deltaId != null;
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
}
