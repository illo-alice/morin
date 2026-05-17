using System;
using UnityEngine;

public sealed class WorldPersistenceSaveAdapter : MonoBehaviour, ISaveable, ISaveKeyProvider, IVoidBootable
{
    [SerializeField] private int _bootSequenceNumber = 2;
    [SerializeField] private bool _loadDuringBoot = true;

    public int BootSequenceNumber => _bootSequenceNumber;
    public string SaveKey => "world.persistence";

    public void Boot()
    {
        PersistentWorldObjectPrefabRegistry.RegisterSceneRegistries();

        if (_loadDuringBoot && SaveManager.Instance != null)
            SaveManager.Instance.TryRestore(this);
    }

    public bool TryCaptureSave(out string json)
    {
        PersistentWorldObjectPrefabRegistry.RegisterSceneRegistries();
        SaveLoadedProceduralPropDeltas();

        json = JsonUtility.ToJson(new State
        {
            propDeltas = PropDeltaStore.CaptureSaveData(),
            worldObjects = PersistentWorldObjectUtility.CaptureSaveData()
        });
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        var state = JsonUtility.FromJson<State>(json);
        PropDeltaStore.RestoreSaveData(state.propDeltas);
        PersistentWorldObjectUtility.RestoreSaveData(state.worldObjects);
    }

    private static void SaveLoadedProceduralPropDeltas()
    {
        var streamers = FindObjectsByType<ChunkStreamer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (var i = 0; i < streamers.Length; i++)
            streamers[i].SaveLoadedPropDeltas();
    }

    [Serializable]
    private sealed class State
    {
        public PropDeltaStoreSaveData propDeltas;
        public PersistentWorldObjectStoreSaveData worldObjects;
    }
}
