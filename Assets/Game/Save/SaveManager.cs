using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SaveManager : MonoBehaviour
{
    private const string DefaultSaveFileName = "save.json";
    private const string MenuSceneName = "Menu";

    [SerializeField] private string _savePath;
    [SerializeField, Min(1)] private int _objectsPerFrame = 8;
    [SerializeField] private bool _loadOnAwake;
    [SerializeField] private bool _saveOnApplicationQuit = true;
    [SerializeField] private bool _autoSaveEnabled = true;
    [SerializeField] private bool _captureSaveScreenshot = true;
    [SerializeField, Min(64)] private int _saveScreenshotWidth = 640;
    [SerializeField, Min(64)] private int _saveScreenshotHeight = 360;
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

    public static SaveManager EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        var existing = FindFirstObjectByType<SaveManager>(FindObjectsInactive.Include);

        if (existing != null)
            return existing;

        var saveManagerObject = new GameObject(nameof(SaveManager));
        return saveManagerObject.AddComponent<SaveManager>();
    }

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
        if (!TryCaptureSaveFile(true, out var saveFile))
            return;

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

    public bool PreloadSelectedSave()
    {
        if (!TryReadSaveFile(out var saveFile))
            return false;

        CacheLoadedEntries(saveFile);
        Progress = 1f;
        return true;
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
        if (!string.IsNullOrWhiteSpace(SaveSlotRegistry.CurrentSaveId))
        {
            DeleteSave(SaveSlotRegistry.CurrentSaveId);
            return;
        }

        if (SaveSlotRegistry.TryGetLatestSave(out var latest))
            DeleteSave(latest.id);
    }

    public void DeleteSave(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return;

        SaveSlotRegistry.DeleteSave(saveId);
        ClearLoadedEntriesForSave(saveId);
    }

    public void ClearLoadedEntriesForSave(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId) || !string.Equals(_loadedEntriesSaveId, saveId, StringComparison.Ordinal))
            return;

        _loadedEntriesByKey.Clear();
        _loadedEntriesSaveId = null;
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
        if (!CanWriteGameplaySave())
            return false;

        _targetsBuffer.Clear();
        _targetsBuffer.AddRange(FindSaveTargets());

        if (requireTargets && _targetsBuffer.Count == 0)
            return false;

        _workingSaveFile = new SaveFile
        {
            saveId = SaveSlotRegistry.CurrentSaveId,
            saveName = SaveSlotRegistry.CurrentSaveName,
            worldSeed = SaveSlotRegistry.ResolveSeedText(WorldParameters.runtimeSeed),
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

    private bool TryCaptureSaveFile(bool requireTargets, out SaveFile saveFile)
    {
        saveFile = null;

        if (!CanWriteGameplaySave())
            return false;

        var targets = FindSaveTargets();

        if (requireTargets && targets.Count == 0)
            return false;

        saveFile = new SaveFile
        {
            saveId = SaveSlotRegistry.CurrentSaveId,
            saveName = SaveSlotRegistry.CurrentSaveName,
            worldSeed = SaveSlotRegistry.ResolveSeedText(WorldParameters.runtimeSeed),
            savedAtUtc = DateTime.UtcNow.ToString("O"),
            entries = new List<SaveEntry>()
        };

        for (var i = 0; i < targets.Count; i++)
            CaptureTarget(targets[i], saveFile);

        return true;
    }

    private void CaptureTarget(SaveTarget target, SaveFile saveFile)
    {
        if (!target.saveable.TryCaptureSave(out var json) || string.IsNullOrEmpty(json))
            return;

        saveFile.entries.Add(new SaveEntry
        {
            key = target.key,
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

            result.Add(new SaveTarget(saveable, key));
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
            saveFile = ParseSaveFile(json);
            var seed = SaveSlotRegistry.ParseSeed(saveFile?.worldSeed);

            if (saveFile != null)
                WorldParameters.runtimeSeed = seed;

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

            if (string.IsNullOrWhiteSpace(saveFile.saveName))
                saveFile.saveName = SaveSlotRegistry.GetSaveName(saveFile.saveId);

            saveFile.worldSeed = SaveSlotRegistry.ResolveSeedText(WorldParameters.runtimeSeed);
            saveFile.savedAtUtc = DateTime.UtcNow.ToString("O");
            File.WriteAllText(path, CreateSaveFileJson(saveFile));
            CaptureScreenshot(saveFile.saveId);
            SaveSlotRegistry.NotifySaved(saveFile.saveId, saveFile.saveName, SaveSlotRegistry.ParseSeed(saveFile.worldSeed), saveFile.worldSeed);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to write save file '{path}': {exception.Message}");
        }
    }

    public static SaveFile ParseSaveFile(string json)
    {
        var root = JObject.Parse(json);
        var saveFile = new SaveFile
        {
            saveId = root.Value<string>(nameof(SaveFile.saveId)),
            saveName = root.Value<string>(nameof(SaveFile.saveName)),
            worldSeed = ReadSeedText(root[nameof(SaveFile.worldSeed)]),
            savedAtUtc = root.Value<string>(nameof(SaveFile.savedAtUtc)),
            entries = new List<SaveEntry>()
        };

        if (root[nameof(SaveFile.entries)] is not JArray entries)
            return saveFile;

        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i] is not JObject entryObject)
                continue;

            var key = entryObject.Value<string>(nameof(SaveEntry.key));
            var valueToken = entryObject[nameof(SaveEntry.json)];

            if (string.IsNullOrEmpty(key) || valueToken == null || valueToken.Type == JTokenType.Null)
                continue;

            saveFile.entries.Add(new SaveEntry
            {
                key = key,
                json = valueToken.Type == JTokenType.String
                    ? valueToken.Value<string>()
                    : valueToken.ToString(Formatting.None)
            });
        }

        return saveFile;
    }

    public static string CreateSaveFileJson(SaveFile saveFile)
    {
        var root = new JObject
        {
            [nameof(SaveFile.saveId)] = saveFile.saveId,
            [nameof(SaveFile.saveName)] = saveFile.saveName,
            [nameof(SaveFile.worldSeed)] = saveFile.worldSeed,
            [nameof(SaveFile.savedAtUtc)] = saveFile.savedAtUtc
        };

        var entries = new JArray();

        if (saveFile.entries != null)
        {
            for (var i = 0; i < saveFile.entries.Count; i++)
            {
                var entry = saveFile.entries[i];

                if (entry == null || string.IsNullOrEmpty(entry.key) || string.IsNullOrEmpty(entry.json))
                    continue;

                entries.Add(new JObject
                {
                    [nameof(SaveEntry.key)] = entry.key,
                    [nameof(SaveEntry.json)] = ParseEntryJson(entry.json)
                });
            }
        }

        root[nameof(SaveFile.entries)] = entries;
        return root.ToString(Formatting.Indented);
    }

    private static JToken ParseEntryJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return JValue.CreateNull();

        try
        {
            return JToken.Parse(json);
        }
        catch (JsonReaderException)
        {
            return json;
        }
    }

    private static string ReadSeedText(JToken token)
    {
        return token == null || token.Type == JTokenType.Null
            ? null
            : SaveSlotRegistry.FormatSeedText(token.ToString());
    }

    private void CaptureScreenshot(string saveId)
    {
        if (!_captureSaveScreenshot || string.IsNullOrWhiteSpace(saveId) || !CanCaptureSaveScreenshot())
            return;

        if (!G.TryGet<ISaveScreenshotCameraProvider>(out var cameraProvider) || cameraProvider.SaveScreenshotCamera == null)
            return;

        CaptureCameraScreenshot(cameraProvider.SaveScreenshotCamera, SaveSlotRegistry.GetScreenshotPath(saveId));
    }

    private static bool CanCaptureSaveScreenshot()
    {
        var activeScene = SceneManager.GetActiveScene();
        return activeScene.IsValid() && !string.Equals(activeScene.name, MenuSceneName, StringComparison.Ordinal);
    }

    private static bool CanWriteGameplaySave()
    {
        var activeScene = SceneManager.GetActiveScene();
        return activeScene.IsValid() && !string.Equals(activeScene.name, MenuSceneName, StringComparison.Ordinal);
    }

    private void CaptureCameraScreenshot(Camera camera, string screenshotPath)
    {
        var previousTargetTexture = camera.targetTexture;
        var previousActiveTexture = RenderTexture.active;
        var renderTexture = RenderTexture.GetTemporary(_saveScreenshotWidth, _saveScreenshotHeight, 24, RenderTextureFormat.ARGB32);
        var texture = new Texture2D(_saveScreenshotWidth, _saveScreenshotHeight, TextureFormat.RGB24, false);

        try
        {
            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();

            texture.ReadPixels(new Rect(0f, 0f, _saveScreenshotWidth, _saveScreenshotHeight), 0, 0);
            texture.Apply();

            File.WriteAllBytes(screenshotPath, texture.EncodeToPNG());
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to capture save screenshot '{screenshotPath}': {exception.Message}");
        }
        finally
        {
            camera.targetTexture = previousTargetTexture;
            RenderTexture.active = previousActiveTexture;
            RenderTexture.ReleaseTemporary(renderTexture);
            Destroy(texture);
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
        public readonly ISaveable saveable;
        public readonly string key;

        public SaveTarget(ISaveable saveable, string key)
        {
            this.saveable = saveable;
            this.key = key;
        }
    }

    [Serializable]
    public sealed class SaveFile
    {
        public string saveId;
        public string saveName;
        public string worldSeed;
        public string savedAtUtc;
        public List<SaveEntry> entries;
    }

    [Serializable]
    public sealed class SaveEntry
    {
        public string key;
        public string json;
    }
}

public static class SaveSlotRegistry
{
    private const string SaveFolderName = "Saves";
    private const string SaveExtension = ".json";
    private const string ScreenshotExtension = ".png";

    public static string CurrentSaveId { get; private set; }
    public static string CurrentSaveName { get; private set; }
    public static int CurrentSeed { get; private set; }
    public static string CurrentSeedText { get; private set; }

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

    public static SaveSlotInfo CreateNewSave(int seed, string saveName = null, string seedText = null)
    {
        var now = DateTime.UtcNow.ToString("O");
        var saveId = $"save_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}".Substring(0, 28);
        saveName = ResolveSaveName(saveName);
        seedText = FormatSeedText(string.IsNullOrWhiteSpace(seedText) ? seed.ToString() : seedText);
        CurrentSaveId = saveId;
        CurrentSaveName = saveName;
        CurrentSeed = seed;
        CurrentSeedText = seedText;

        Directory.CreateDirectory(GetSaveDirectory());

        var saveFile = new SaveManager.SaveFile
        {
            saveId = saveId,
            saveName = saveName,
            worldSeed = seedText,
            savedAtUtc = now,
            entries = new List<SaveManager.SaveEntry>()
        };

        File.WriteAllText(GetSavePath(saveId), SaveManager.CreateSaveFileJson(saveFile));

        return new SaveSlotInfo(saveId, saveName, seed, seedText, now, GetSavePath(saveId), GetScreenshotPath(saveId));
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
        CurrentSaveName = save.name;
        CurrentSeed = save.worldSeed;
        CurrentSeedText = save.worldSeedText;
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

    public static void DeleteSave(SaveSlotInfo save)
    {
        DeleteSave(save.id);
    }

    public static void DeleteSave(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return;

        var savePath = GetSavePath(saveId);
        if (File.Exists(savePath))
            File.Delete(savePath);

        DeleteScreenshot(saveId);

        if (string.Equals(CurrentSaveId, saveId, StringComparison.Ordinal))
        {
            CurrentSaveId = null;
            CurrentSaveName = null;
            CurrentSeed = 0;
            CurrentSeedText = null;
        }

        if (SaveManager.Instance != null)
            SaveManager.Instance.ClearLoadedEntriesForSave(saveId);
    }

    public static void DeleteScreenshot(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return;

        var screenshotPath = GetScreenshotPath(saveId);
        if (File.Exists(screenshotPath))
            File.Delete(screenshotPath);
    }

    public static void NotifySaved(string saveId, string saveName, int seed, string seedText)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return;

        CurrentSaveId = saveId;
        CurrentSaveName = string.IsNullOrWhiteSpace(saveName) ? GetSaveName(saveId) : saveName.Trim();
        CurrentSeed = seed;
        CurrentSeedText = FormatSeedText(string.IsNullOrWhiteSpace(seedText) ? seed.ToString() : seedText);
    }

    public static string GetSaveName(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId))
            return ResolveSaveName(null);

        var path = GetSavePath(saveId);

        if (File.Exists(path) && TryReadInfo(path, out var info) && !string.IsNullOrWhiteSpace(info.name))
            return info.name;

        return ResolveSaveName(null);
    }

    public static string GetSavePath(string saveId)
    {
        return Path.Combine(GetSaveDirectory(), $"{saveId}{SaveExtension}");
    }

    public static string GetScreenshotPath(string saveId)
    {
        return Path.Combine(GetSaveDirectory(), $"{saveId}{ScreenshotExtension}");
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
            var header = SaveManager.ParseSaveFile(json);

            if (header == null || string.IsNullOrWhiteSpace(header.saveId))
                return false;

            var seed = ParseSeed(header.worldSeed);
            info = new SaveSlotInfo(header.saveId, header.saveName, seed, FormatSeedText(header.worldSeed), header.savedAtUtc, path, GetScreenshotPath(header.saveId));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to read save slot '{path}': {exception.Message}");
            return false;
        }
    }

    private static string ResolveSaveName(string saveName)
    {
        if (!string.IsNullOrWhiteSpace(saveName))
            return saveName.Trim();

        return $"SAVE {GetSaves().Count + 1}";
    }

    public static string ResolveSeedText(int seed)
    {
        if (!string.IsNullOrWhiteSpace(CurrentSeedText) && ParseSeed(CurrentSeedText) == seed)
            return CurrentSeedText;

        return FormatSeed(seed);
    }

    public static string FormatSeed(int seed)
    {
        return Mathf.Clamp(seed, 0, 99999999).ToString("D8");
    }

    public static string FormatSeedText(string seedText)
    {
        return FormatSeed(ParseSeed(seedText));
    }

    public static int ParseSeed(string seedText)
    {
        return int.TryParse(seedText, out var seed)
            ? Mathf.Clamp(seed, 0, 99999999)
            : 0;
    }
}

public readonly struct SaveSlotInfo
{
    public readonly string id;
    public readonly string name;
    public readonly int worldSeed;
    public readonly string worldSeedText;
    public readonly string savedAtUtc;
    public readonly string path;
    public readonly string screenshotPath;

    public SaveSlotInfo(string id, string name, int worldSeed, string worldSeedText, string savedAtUtc, string path, string screenshotPath)
    {
        this.id = id;
        this.name = name;
        this.worldSeed = worldSeed;
        this.worldSeedText = worldSeedText;
        this.savedAtUtc = savedAtUtc;
        this.path = path;
        this.screenshotPath = screenshotPath;
    }
}
