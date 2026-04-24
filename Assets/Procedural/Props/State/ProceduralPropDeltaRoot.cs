using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class ProceduralPropDeltaRoot : MonoBehaviour
{
    [SerializeField, HideInInspector] private int _nextId = 1;

    private void Reset()
    {
        EnsureIds();
    }

    private void OnValidate()
    {
        EnsureIds();
    }

    [ContextMenu("Assign Prop Delta Ids")]
    private void EnsureIds()
    {
        var deltaIds = GetComponentsInChildren<PropDeltaId>(true);
        var usedIds = new HashSet<int>();

        for (var i = 0; i < deltaIds.Length; i++)
        {
            var deltaId = deltaIds[i];
            var currentId = deltaId.Id;

            if (currentId > 0 && !usedIds.Contains(currentId))
            {
                usedIds.Add(currentId);
                continue;
            }

            var assignedId = GetNextFreeId(usedIds);
            deltaId.Assign(assignedId);
            usedIds.Add(assignedId);
        }

        _nextId = Mathf.Max(_nextId, usedIds.Count + 1);

#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private int GetNextFreeId(HashSet<int> usedIds)
    {
        _nextId = Mathf.Max(1, _nextId);

        while (usedIds.Contains(_nextId))
            _nextId++;

        return _nextId++;
    }
}
