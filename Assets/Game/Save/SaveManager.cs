using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SaveManager : MonoBehaviour
{
    private const string DefaultSaveFileName = "save.json";

    [SerializeField] private string _savePath;
    [SerializeField, Min(1)] private int _objectsPerFrame = 8;
    [SerializeField] private bool _loadOnAwake;
    [SerializeField] private bool _saveOnApplicationQuit = true;
    [SerializeField] private bool _autoSaveEnabled = true;
    [SerializeField, Min(1f)] private float _autoSaveIntervalSeconds = 10f;

    private readonly List<SaveTarget> _targetsBuffer = new();
    private readonly Dictionary<string, SaveEntry> _loadedEntriesByKey = new();

    private string _loadedEntriesSaveId;
    private UniTaskCompletionSource _saveCompletion;
    private UniTaskCompletionSource _loadCompletion;
    private bool _isSaving;
    private bool _isLoading;
    private int _workIndex;
    private float _autoSaveTimer;
    private SaveFile _workingSaveFile;

    public static SaveManager Instance { get; private set; }
    public float Progress { get; private set; }
    public bool IsBusy => _isSaving || _isLoading;
    public string FullSavePath => ResolveSavePath();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        G.Register(this);

        if (_loadOnAwake)
            Load().Forget();
    }

    private void Update()
    {
        AutoSaveWork();
        SaveWork();
        LoadWork();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            G.Unregister(this);
            Instance = null;
        }
    }

    private void OnApplicationQuit()
    {
        if (_saveOnApplicationQuit && !_isSaving)
            SaveImmediate();
    }

    public UniTask Save()
    {
        return Save(false);
    }

    private UniTask Save(bool requireTargets)
    {
        if (_isLoading)
        {
            Debug.LogWarning($"{nameof(SaveManager)} cannot save while loading.");
            return _loadCompletion.Task;
        }

        if (_isSaving)
            return _saveCompletion.Task;

        if (!BeginSave(requireTargets))
            return UniTask.CompletedTask;

        return _saveCompletion.Task;
    }

    public UniTask Save(string saveId)
    {
        if (!SaveSlotRegistry.SelectSave(saveId))
        {
            Debug.LogWarning($"Save slot '{saveId}' was not found.");
            return UniTask.CompletedTask;
        }

        return Save();
    }

    public void SaveImmediate()
    {
        var saveFile = CaptureSaveFile();
        WriteSaveFile(saveFile);
        Progress = 1f;
    }

    public void SaveImmediate(string saveId)
    {
        if (!SaveSlotRegistry.SelectSave(saveId))
        {
            Debug.LogWarning($"Save slot '{saveId}' was not found.");
            return;
        }

        SaveImmediate();
    }

    public UniTask Load()
    {
        if (_isSaving)
        {
            Debug.LogWarning($"{nameof(SaveManager)} cannot load while saving.");
            return _saveCompletion.Task;
        }

        if (_isLoading)
            return _loadCompletion.Task;

        BeginLoad();
        return _loadCompletion.Task;
    }

    public void LoadImmediate()
    {
        if (!TryReadSaveFile(out var saveFile))
            return;

        CacheLoadedEntries(saveFile);
        var targets = FindSaveTargets();

        for (var i = 0; i < targets.Count; i++)
            RestoreTarget(targets[i]);

        Progress = 1f;
    }

    public bool TryRestore(MonoBehaviour behaviour)
    {
        if (behaviour is not ISaveable saveable)
            return false;

        var key = CreateSaveKey(behaviour);

        if (string.IsNullOrEmpty(key) || !TryGetSaveEntryJson(key, out var json))
            return false;

        saveable.RestoreSave(json);
        return true;
    }

    public bool TryGetSaveEntryJson(string key, out string json)
    {
        json = null;

        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (!IsLoadedEntryCacheCurrent())
        {
            _loadedEntriesByKey.Clear();
            _loadedEntriesSaveId = null;
        }

        if (_loadedEntriesByKey.Count == 0 && TryReadSaveFile(out var saveFile))
            CacheLoadedEntries(saveFile);

        if (!_loadedEntriesByKey.TryGetValue(key, out var entry) || string.IsNullOrEmpty(entry.json))
            return false;

        json = entry.json;
        return true;
    }

    public bool HasSave()
    {
        return SaveSlotRegistry.HasCurrentOrLatestSave();
    }

    public void DeleteSave()
    {
        var path = ResolveSavePath();

        if (File.Exists(path))
            File.Delete(path);
    }

    private void AutoSaveWork()
    {
        if (!_autoSaveEnabled || _autoSaveIntervalSeconds <= 0f || IsBusy)
            return;

        if (!HasSave())
        {
            _autoSaveTimer = 0f;
            return;
        }

        _autoSaveTimer += Time.unscaledDeltaTime;

        if (_autoSaveTimer < _autoSaveIntervalSeconds)
            return;

        _autoSaveTimer = 0f;
        Save(true).Forget();
    }

    private bool BeginSave(bool requireTargets)
    {
        _targetsBuffer.Clear();
        _targetsBuffer.AddRange(FindSaveTargets());

        if (requireTargets && _targetsBuffer.Count == 0)
            return false;

        _workingSaveFile = new SaveFile
        {
            version = 1,
            saveId = SaveSlotRegistry.CurrentSaveId,
            worldSeed = WorldParameters.runtimeSeed,
            savedAtUtc = DateTime.UtcNow.ToString("O"),
            entries = new List<SaveEntry>(_targetsBuffer.Count)
        };

        _workIndex = 0;
        Progress = 0f;
        _saveCompletion = new UniTaskCompletionSource();
        _isSaving = true;
        return true;
    }

    private void SaveWork()
    {
        if (!_isSaving)
            return;

        var counter = _objectsPerFrame;

        while (_workIndex < _targetsBuffer.Count && counter > 0)
        {
            CaptureTarget(_targetsBuffer[_workIndex], _workingSaveFile);
            _workIndex++;
            counter--;
        }

        Progress = _targetsBuffer.Count == 0 ? 1f : (float)_workIndex / _targetsBuffer.Count;

        if (_workIndex < _targetsBuffer.Count)
            return;

        WriteSaveFile(_workingSaveFile);
        FinishSave();
    }

    private void BeginLoad()
    {
        _loadCompletion = new UniTaskCompletionSource();
        Progress = 0f;

        if (!TryReadSaveFile(out var saveFile))
        {
            Progress = 1f;
            _loadCompletion.TrySetResult();
            return;
        }

        CacheLoadedEntries(saveFile);
        _targetsBuffer.Clear();
        _targetsBuffer.AddRange(FindSaveTargets());

        _workIndex = 0;
        _isLoading = true;
    }

    private void LoadWork()
    {
        if (!_isLoading)
            return;

        var counter = _objectsPerFrame;

        while (_workIndex < _targetsBuffer.Count && counter > 0)
        {
            RestoreTarget(_targetsBuffer[_workIndex]);
            _workIndex++;
            counter--;
        }

        Progress = _targetsBuffer.Count == 0 ? 1f : (float)_workIndex / _targetsBuffer.Count;

        if (_workIndex < _targetsBuffer.Count)
            return;

        FinishLoad();
    }

    private SaveFile CaptureSaveFile()
    {
        var saveFile = new SaveFile
        {
            version = 1,
            saveId = SaveSlotRegistry.CurrentSaveId,
            worldSeed = WorldParameters.runtimeSeed,
            savedAtUtc = DateTime.UtcNow.ToString("O"),
            entries = new List<SaveEntry>()
        };

        var targets = FindSaveTargets();

        for (var i = 0; i < targets.Count; i++)
            CaptureTarget(targets[i], saveFile);

        return saveFile;
    }

    private void CaptureTarget(SaveTarget target, SaveFile saveFile)
    {
        if (!target.saveable.TryCaptureSave(out var json) || string.IsNullOrEmpty(json))
            return;

        saveFile.entries.Add(new SaveEntry
        {
            key = target.key,
            componentType = target.behaviour.GetType().AssemblyQualifiedName,
            json = json
        });
    }

    private void RestoreTarget(SaveTarget target)
    {
        if (_loadedEntriesByKey.TryGetValue(target.key, out var entry))
            target.saveable.RestoreSave(entry.json);
    }

    private List<SaveTarget> FindSaveTargets()
    {
        var result = new List<SaveTarget>();
        var usedKeys = new HashSet<string>();
        var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (var i = 0; i < behaviours.Length; i++)
        {
            var behaviour = behaviours[i];

            if (behaviour is not ISaveable saveable)
                continue;

            var key = CreateSaveKey(behaviour);

            if (string.IsNullOrEmpty(key))
                continue;

            if (!usedKeys.Add(key))
            {
                Debug.LogWarning($"Duplicate save key '{key}' on '{behaviour.name}'. Add {nameof(SaveIdentity)} or implement {nameof(ISaveKeyProvider)}.", behaviour);
                continue;
            }

            result.Add(new SaveTarget(behaviour, saveable, key));
        }

        return result;
    }

    private string CreateSaveKey(MonoBehaviour behaviour)
    {
        if (behaviour is ISaveKeyProvider keyProvider && !string.IsNullOrWhiteSpace(keyProvider.SaveKey))
            return keyProvider.SaveKey;

        if (behaviour.TryGetComponent(out SaveIdentity identity) && !string.IsNullOrWhiteSpace(identity.Id))
            return $"{identity.Id}:{behaviour.GetType().FullName}";

        var scene = behaviour.gameObject.scene;
        var sceneKey = scene.IsValid() ? scene.path : SceneManager.GetActiveScene().path;
        var hierarchyPath = GetHierarchyPath(behaviour.transform);
        var componentIndex = GetComponentTypeIndex(behaviour);

        return $"{sceneKey}/{hierarchyPath}:{behaviour.GetType().FullName}:{componentIndex}";
    }

    private static string GetHierarchyPath(Transform transform)
    {
        var parts = new Stack<string>();
        var current = transform;

        while (current != null)
        {
            parts.Push($"{current.GetSiblingIndex()}_{current.name}");
            current = current.parent;
        }

        return string.Join("/", parts);
    }

    private static int GetComponentTypeIndex(MonoBehaviour behaviour)
    {
        var components = behaviour.GetComponents<MonoBehaviour>();
        var index = 0;

        for (var i = 0; i < components.Length; i++)
        {
            if (components[i] == behaviour)
                return index;

            if (components[i] != null && components[i].GetType() == behaviour.GetType())
                index++;
        }

        return index;
    }

    private void CacheLoadedEntries(SaveFile saveFile)
    {
        _loadedEntriesByKey.Clear();
        _loadedEntriesSaveId = saveFile?.saveId;

        if (string.IsNullOrWhiteSpace(_loadedEntriesSaveId))
            _loadedEntriesSaveId = SaveSlotRegistry.CurrentSaveId;

        if (saveFile?.entries == null)
            return;

        for (var i = 0; i < saveFile.entries.Count; i++)
        {
            var entry = saveFile.entries[i];

            if (!string.IsNullOrEmpty(entry.key))
                _loadedEntriesByKey[entry.key] = entry;
        }
    }

    private bool IsLoadedEntryCacheCurrent()
    {
        if (_loadedEntriesByKey.Count == 0)
            return true;

        return string.Equals(_loadedEntriesSaveId, SaveSlotRegistry.CurrentSaveId, StringComparison.Ordinal);
    }

    private bool TryReadSaveFile(out SaveFile saveFile)
    {
        saveFile = null;
        var path = ResolveSavePath();

        if (!File.Exists(path))
            return false;

        try
        {
            var json = File.ReadAllText(path);
            saveFile = JsonUtility.FromJson<SaveFile>(json);
            if (saveFile != null && saveFile.worldSeed != 0)
                WorldParameters.runtimeSeed = saveFile.worldSeed;

            return saveFile != null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to read save file '{path}': {exception.Message}");
            return false;
        }
    }

    private void WriteSaveFile(SaveFile saveFile)
    {
        var path = ResolveSavePath();
        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        try
        {
            if (string.IsNullOrWhiteSpace(saveFile.saveId))
                saveFile.saveId = SaveSlotRegistry.CurrentSaveId;

            saveFile.worldSeed = WorldParameters.runtimeSeed;
            saveFile.savedAtUtc = DateTime.UtcNow.ToString("O");
            File.WriteAllText(path, JsonUtility.ToJson(saveFile, true));
            SaveSlotRegistry.NotifySaved(saveFile.saveId, saveFile.worldSeed, saveFile.savedAtUtc);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to write save file '{path}': {exception.Message}");
        }
    }

    private string ResolveSavePath()
    {
        if (!string.IsNullOrWhiteSpace(SaveSlotRegistry.CurrentSaveId))
            return SaveSlotRegistry.GetSavePath(SaveSlotRegistry.CurrentSaveId);

        if (SaveSlotRegistry.TryGetLatestSave(out var latest))
            return latest.path;

        if (string.IsNullOrWhiteSpace(_savePath))
            return Path.Combine(Application.persistentDataPath, DefaultSaveFileName);

        return Path.IsPathRooted(_savePath)
            ? _savePath
            : Path.Combine(Application.persistentDataPath, _savePath);
    }

    private void FinishSave()
    {
        _targetsBuffer.Clear();
        _workingSaveFile = null;
        _isSaving = false;
        Progress = 1f;
        _saveCompletion.TrySetResult();
    }

    private void FinishLoad()
    {
        _targetsBuffer.Clear();
        _isLoading = false;
        Progress = 1f;
        _loadCompletion.TrySetResult();
    }

    private readonly struct SaveTarget
    {
        public readonly MonoBehaviour behaviour;
        public readonly ISaveable saveable;
        public readonly string key;

        public SaveTarget(MonoBehaviour behaviour, ISaveable saveable, string key)
        {
            this.behaviour = behaviour;
            this.saveable = saveable;
            this.key = key;
        }
    }

    [Serializable]
    public sealed class SaveFile
    {
        public int version;
        public string saveId;
        public int worldSeed;
        public string savedAtUtc;
        public List<SaveEntry> entries;
    }

    [Serializable]
    public sealed class SaveEntry
    {
        public string key;
        public string componentType;
        public string json;
    }
}

public static class SaveSlotRegistry
{
    private const string SaveFolderName = "Saves";
    private const string SaveExtension = ".json";

    public static string CurrentSaveId { get; private set; }
    public static int CurrentSeed { get; private set; }

    public static IReadOnlyList<SaveSlotInfo> GetSaves()
    {
        var result = new List<SaveSlotInfo>();
        var directory = GetSaveDirectory();

        if (!Directory.Exists(directory))
            return result;

        var files = Directory.GetFiles(directory, $"*{SaveExtension}");

        for (var i = 0; i < files.Length; i++)
        {
            if (TryReadInfo(files[i], out var info))
                result.Add(info);
        }

        result.Sort((first, second) => string.CompareOrdinal(second.savedAtUtc, first.savedAtUtc));
        return result;
    }

    public static bool HasAnySave()
    {
        return GetSaves().Count > 0;
    }

    public static bool HasCurrentOrLatestSave()
    {
        return !string.IsNullOrWhiteSpace(CurrentSaveId)
            ? File.Exists(GetSavePath(CurrentSaveId))
            : HasAnySave();
    }

    public static bool TryGetLatestSave(out SaveSlotInfo save)
    {
        var saves = GetSaves();

        if (saves.Count > 0)
        {
            save = saves[0];
            return true;
        }

        save = default;
        return false;
    }

    public static SaveSlotInfo CreateNewSave(int seed)
    {
        var now = DateTime.UtcNow.ToString("O");
        var saveId = $"save_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}".Substring(0, 28);
        CurrentSaveId = saveId;
        CurrentSeed = seed;

        Directory.CreateDirectory(GetSaveDirectory());

        var saveFile = new SaveManager.SaveFile
        {
            version = 1,
            saveId = saveId,
            worldSeed = seed,
            savedAtUtc = now,
            entries = new List<SaveManager.SaveEntry>()
        };

        File.WriteAllText(GetSavePath(saveId), JsonUtility.ToJson(saveFile, true));

        return new SaveSlotInfo(saveId, seed, now, GetSavePath(saveId));
    }

    public static bool SelectLatestSave()
    {
        if (!TryGetLatestSave(out var latest))
            return false;

        SelectSave(latest);
        return true;
    }

    public static void SelectSave(SaveSlotInfo save)
    {
        CurrentSaveId = save.id;
        CurrentSeed = save.worldSeed;
        WorldParameters.runtimeSeed = save.worldSeed;
    }

    public static bool SelectSave(string saveId)
    {
        var saves = GetSaves();

        for (var i = 0; i < saves.Count; i++)
        {
            if (saves[i].id != saveId)
                continue;

            SelectSave(saves[i]);
            return true;
        }

        return false;
    }

    public static void NotifySaved(string saveId, int seed, string savedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return;

        CurrentSaveId = saveId;
        CurrentSeed = seed;
    }

    public static string GetSavePath(string saveId)
    {
        return Path.Combine(GetSaveDirectory(), $"{saveId}{SaveExtension}");
    }

    private static string GetSaveDirectory()
    {
        return Path.Combine(Application.persistentDataPath, SaveFolderName);
    }

    private static bool TryReadInfo(string path, out SaveSlotInfo info)
    {
        info = default;

        try
        {
            var json = File.ReadAllText(path);
            var header = JsonUtility.FromJson<SaveManager.SaveFile>(json);

            if (header == null || string.IsNullOrWhiteSpace(header.saveId))
                return false;

            info = new SaveSlotInfo(header.saveId, header.worldSeed, header.savedAtUtc, path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to read save slot '{path}': {exception.Message}");
            return false;
        }
    }
}

public readonly struct SaveSlotInfo
{
    public readonly string id;
    public readonly int worldSeed;
    public readonly string savedAtUtc;
    public readonly string path;

    public SaveSlotInfo(string id, int worldSeed, string savedAtUtc, string path)
    {
        this.id = id;
        this.worldSeed = worldSeed;
        this.savedAtUtc = savedAtUtc;
        this.path = path;
    }
}
