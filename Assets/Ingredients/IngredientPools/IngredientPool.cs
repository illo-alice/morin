using System;
using System.Collections;
using System.Collections.Generic;
using LiquidVolumeFX;
using UnityEngine;

public class IngredientPool : MonoBehaviour, IProgressBootable
{
    [SerializeField] private int _bootSequenceNumber = 7;
    [SerializeField] private IngredientFlaskHolder[] _flaskPrefabs;
    [SerializeField] private BiomeIngredientPoolConfig[] _biomePools;
    [SerializeField] private TextAsset _nameDictionaryJson;
    [SerializeField, Min(1)] private int _defaultPoolSize = 8;
    [SerializeField, Min(1)] private int _maxCountInSlot = 8;
    [SerializeField, Range(0f, 1f)] private float _chanceToChooseCrash = 1f;
    [SerializeField, Range(0f, 1f)] private float _chanceToChooseCollect = 0f;
    [SerializeField, Range(0f, 1f)] private float _chanceToCrash = 0.35f;
    [SerializeField, Range(0f, 1f)] private float _chanceToCollect = 0.35f;
    [SerializeField, Min(1)] private int _minFromIngredients = 1;
    [SerializeField, Min(1)] private int _maxFromIngredients = 3;
    [SerializeField, Range(0f, 1f)] private float _chanceToGenerateFromExisting = 0.35f;
    [SerializeField, Range(0f, 1f)] private float _minLiquidAlpha = 0.75f;
    [SerializeField] private bool _generateIcons = true;
    [SerializeField, Min(16)] private int _iconSize = 128;
    [SerializeField] private Camera _iconCamera;
    [SerializeField] private Transform _iconStage;

    private readonly Dictionary<BiomeType, IngredientData[]> _dataByBiome = new();
    private readonly Dictionary<int, IngredientData> _dataById = new();
    private static readonly IReadOnlyDictionary<BiomeType, IngredientData[]> EmptyDataByBiome =
        new Dictionary<BiomeType, IngredientData[]>();

    private IngredientNameDictionary _nameDictionary;

    public static IngredientPool Instance { get; private set; }
    public static IReadOnlyDictionary<BiomeType, IngredientData[]> IngredientDataByBiome => Instance != null ? Instance._dataByBiome : EmptyDataByBiome;
    public static IReadOnlyList<IngredientFlaskHolder> FlaskPrefabs => Instance?._flaskPrefabs;
    public int BootSequenceNumber => _bootSequenceNumber;

    private void OnValidate()
    {
        _maxFromIngredients = Mathf.Max(_minFromIngredients, _maxFromIngredients);
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        _dataByBiome.Clear();
        _dataById.Clear();
    }

    public void Boot()
    {
    }

    public IEnumerator BootRoutine(Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Generating ingredients"));

        _dataByBiome.Clear();
        _dataById.Clear();
        _nameDictionary = LoadNameDictionary();

        var total = Mathf.Max(1, BiomeTypeEnum.Values.Length);
        var generated = 0;

        for (var biomeIndex = 0; biomeIndex < BiomeTypeEnum.Values.Length; biomeIndex++)
        {
            var biomeType = BiomeTypeEnum.Values[biomeIndex];
            var pool = GenerateBiomePool(biomeType);
            _dataByBiome[biomeType] = pool;

            for (var i = 0; i < pool.Length; i++)
            {
                if (_generateIcons)
                    pool[i].Icon = GenerateIcon(pool[i], biomeIndex, i);

                generated++;
                onProgress?.Invoke(new BootProgress((biomeIndex + (i + 1f) / Mathf.Max(1, pool.Length)) / total, $"Generated ingredient {generated}"));
                yield return null;
            }
        }

        onProgress?.Invoke(new BootProgress(1f, $"Generated {generated} ingredients"));
    }

    public static bool TryGetIngredient(int id, out IngredientData data)
    {
        data = null;
        return Instance != null && Instance._dataById.TryGetValue(id, out data);
    }

    public static IngredientData[] GetPool(BiomeType biomeType)
    {
        return Instance != null && Instance._dataByBiome.TryGetValue(biomeType, out var pool)
            ? pool
            : Array.Empty<IngredientData>();
    }

    public static bool TryGetRandomIngredient(BiomeType biomeType, int seed, int index, out IngredientData data)
    {
        data = null;
        var pool = GetPool(biomeType);

        if (pool.Length == 0)
            return false;

        data = pool[RandomUtil.Range(0, pool.Length, seed, index)];
        return true;
    }

    public static IngredientFlaskHolder GetFlaskPrefab(int seed, int index)
    {
        var prefabs = Instance?._flaskPrefabs;

        if (prefabs == null || prefabs.Length == 0)
            return null;

        return prefabs[RandomUtil.Range(0, prefabs.Length, seed, index)];
    }

    public static IngredientFlaskHolder GetFlaskPrefabByIndex(int prefabIndex)
    {
        var prefabs = Instance?._flaskPrefabs;

        if (prefabs == null || prefabs.Length == 0)
            return null;

        return prefabs[Mathf.Abs(prefabIndex) % prefabs.Length];
    }

    public static PersistentWorldObject SpawnIngredient(
        IngredientData data,
        Vector3 position,
        Quaternion rotation,
        int seed,
        int index,
        int preferredPersistentId = 0)
    {
        var prefab = data != null ? GetFlaskPrefabByIndex(data.FlaskPrefabIndex) : null;

        if (prefab == null || data == null)
            return null;

        var instance = Instantiate(prefab.gameObject, position, rotation);
        var holder = instance.GetComponent<IngredientFlaskHolder>();

        if (holder == null)
            holder = instance.GetComponentInChildren<IngredientFlaskHolder>(true);

        if (holder != null)
            holder.Initialize(data);

        return PersistentWorldObjectUtility.RegisterSpawned(instance, prefab.gameObject, preferredPersistentId);
    }

    private IngredientData[] GenerateBiomePool(BiomeType biomeType)
    {
        var config = GetConfig(biomeType);
        var count = Mathf.Max(0, config?.Count ?? _defaultPoolSize);
        var result = new IngredientData[count];
        var existing = new List<IngredientData>();

        for (var i = 0; i < count; i++)
        {
            var data = GenerateIngredient(biomeType, config, i, existing);
            result[i] = data;
            existing.Add(data);
            _dataById[data.Id] = data;
        }

        return result;
    }

    private IngredientData GenerateIngredient(
        BiomeType biomeType,
        BiomeIngredientPoolConfig config,
        int index,
        List<IngredientData> existing)
    {
        var seed = RandomUtil.Hash(WorldParameters.Seed, (int)biomeType, index, 28001);
        var color = GenerateColor(config, seed);
        var color2 = GenerateSecondaryColor(color, seed);
        var rimColor = EnsureMinimumAlpha(Color.Lerp(color, Color.white, 0.35f), seed, 14);
        var murkColor = EnsureMinimumAlpha(Color.Lerp(color, Color.black, RandomUtil.Value01(seed, 1) * 0.5f), seed, 15);

        var data = new IngredientData
        {
            Id = CreateIngredientId(biomeType, index),
            Name = GetIngredientName(config, biomeType, index),
            Description = $"Procedural {biomeType} ingredient",
            MaxCountInSlot = Mathf.Max(1, _maxCountInSlot),
            BiomeType = biomeType,
            FlaskPrefabIndex = GetFlaskPrefabIndex(seed, index),
            LiquidLevel = RandomUtil.Range(35, 95, seed, 2) / 100f,
            LiquidDensity = RandomUtil.Range(60, 160, seed, 3) / 100f,
            LiquidColor = color,
            LiquidColor2 = color2,
            RimColor = rimColor,
            MurkColor = murkColor,
            Murkiness = RandomUtil.Range(5, 75, seed, 4) / 100f,
            Scale = RandomUtil.Range(8, 42, seed, 5) / 100f,
            Viscosity = RandomUtil.Range(15, 100, seed, 6) / 100f,
            BubblesOpacity = RandomUtil.Range(0, 85, seed, 7) / 100f,
            ChanceToChooseCrash = Mathf.Clamp01(_chanceToChooseCrash),
            ChanceToChooseCollect = Mathf.Clamp01(_chanceToChooseCollect),
            ChanceToCrash = Mathf.Clamp01(_chanceToCrash),
            ChanceToCollect = Mathf.Clamp01(_chanceToCollect)
        };

        TryGenerateFrom(data, existing, seed);
        return data;
    }

    private void TryGenerateFrom(IngredientData data, List<IngredientData> existing, int seed)
    {
        if (data == null || existing == null)
            return;

        var minCount = Mathf.Max(1, _minFromIngredients);

        if (existing.Count < minCount)
            return;

        if (RandomUtil.Value01(seed, 101) >= _chanceToGenerateFromExisting)
            return;

        var maxCount = Mathf.Min(Mathf.Max(minCount, _maxFromIngredients), existing.Count);
        var ingredientCount = RandomUtil.Range(minCount, maxCount + 1, seed, 102);
        var candidates = new List<IngredientData>(existing);

        for (var i = 0; i < ingredientCount; i++)
        {
            var sourceIndex = RandomUtil.Range(0, candidates.Count, seed, 103, i);
            var source = candidates[sourceIndex];
            candidates.RemoveAt(sourceIndex);

            data.From.Add(new FromIngredientData
            {
                ingredient = source,
                count = 1
            });
        }
    }

    private Sprite GenerateIcon(IngredientData data, int biomeIndex, int ingredientIndex)
    {
        var prefab = data != null ? GetFlaskPrefabByIndex(data.FlaskPrefabIndex) : null;

        if (prefab == null)
            return null;

        if (_iconCamera == null || _iconStage == null)
            return null;

        var stagePosition = _iconStage.position;
        var instance = Instantiate(prefab.gameObject, stagePosition, _iconStage.rotation);
        instance.transform.SetParent(_iconStage, true);
        var holder = instance.GetComponent<IngredientFlaskHolder>() ?? instance.GetComponentInChildren<IngredientFlaskHolder>(true);

        if (holder != null)
            holder.Initialize(data);

        var previousTarget = _iconCamera.targetTexture;
        var renderTexture = RenderTexture.GetTemporary(_iconSize, _iconSize, 24, RenderTextureFormat.ARGB32);
        _iconCamera.targetTexture = renderTexture;
        _iconCamera.Render();

        var previousActive = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(_iconSize, _iconSize, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, _iconSize, _iconSize), 0, 0);
        texture.Apply();
        RenderTexture.active = previousActive;
        _iconCamera.targetTexture = previousTarget;
        RenderTexture.ReleaseTemporary(renderTexture);
        Destroy(instance);

        return Sprite.Create(texture, new Rect(0, 0, _iconSize, _iconSize), new Vector2(0.5f, 0.5f), _iconSize);
    }

    private int GetFlaskPrefabIndex(int seed, int index)
    {
        if (_flaskPrefabs == null || _flaskPrefabs.Length == 0)
            return 0;

        return RandomUtil.Range(0, _flaskPrefabs.Length, seed, index, 17);
    }

    private BiomeIngredientPoolConfig GetConfig(BiomeType biomeType)
    {
        if (_biomePools == null)
            return null;

        for (var i = 0; i < _biomePools.Length; i++)
        {
            if (_biomePools[i].BiomeType == biomeType)
                return _biomePools[i];
        }

        return null;
    }

    private static int CreateIngredientId(BiomeType biomeType, int index)
    {
        return 100000 + (int)biomeType * 10000 + index;
    }

    private IngredientNameDictionary LoadNameDictionary()
    {
        var source = _nameDictionaryJson;

        if (source == null)
            source = Resources.Load<TextAsset>("IngredientNameDictionary");

        if (source == null || string.IsNullOrWhiteSpace(source.text))
            return new IngredientNameDictionary();

        return JsonUtility.FromJson<IngredientNameDictionary>(source.text) ?? new IngredientNameDictionary();
    }

    private string GetIngredientName(BiomeIngredientPoolConfig config, BiomeType biomeType, int index)
    {
        var names = GetNamesForBiome(biomeType);

        if (names != null && names.Length > 0)
        {
            var nameIndex = GetShuffledNameIndex(biomeType, index, names.Length);
            var name = names[nameIndex];

            if (!string.IsNullOrWhiteSpace(name))
                return index < names.Length ? name : $"{name} {index / names.Length + 1}";
        }

        return $"{GetNamePrefix(config, biomeType)} {index + 1}";
    }

    private string[] GetNamesForBiome(BiomeType biomeType)
    {
        if (_nameDictionary == null)
            return null;

        switch (biomeType)
        {
            case BiomeType.Purple:
                return _nameDictionary.Purple;
            case BiomeType.Yellow:
                return _nameDictionary.Yellow;
            case BiomeType.Red:
                return _nameDictionary.Red;
            default:
                return null;
        }
    }

    private static int GetShuffledNameIndex(BiomeType biomeType, int index, int length)
    {
        if (length <= 1)
            return 0;

        var offset = RandomUtil.Range(0, length, WorldParameters.Seed, (int)biomeType, 41001);
        var step = RandomUtil.Range(1, length, WorldParameters.Seed, (int)biomeType, 41002);

        while (GreatestCommonDivisor(step, length) != 1)
            step++;

        return (offset + index * step) % length;
    }

    private static int GreatestCommonDivisor(int first, int second)
    {
        first = Mathf.Abs(first);
        second = Mathf.Abs(second);

        while (second != 0)
        {
            var remainder = first % second;
            first = second;
            second = remainder;
        }

        return Mathf.Max(1, first);
    }

    private static string GetNamePrefix(BiomeIngredientPoolConfig config, BiomeType biomeType)
    {
        return string.IsNullOrWhiteSpace(config?.NamePrefix) ? biomeType.ToString() : config.NamePrefix;
    }

    private Color GenerateColor(BiomeIngredientPoolConfig config, int seed)
    {
        var baseColor = config?.BaseColor ?? Color.white;
        var hue = RandomUtil.Value01(seed, 10);
        var saturation = RandomUtil.Range(45, 95, seed, 11) / 100f;
        var value = RandomUtil.Range(55, 100, seed, 12) / 100f;
        var randomColor = Color.HSVToRGB(hue, saturation, value);
        var color = Color.Lerp(randomColor, baseColor, Mathf.Clamp01(config?.BaseColorWeight ?? 0.35f));
        return EnsureMinimumAlpha(color, seed, 13);
    }

    private Color GenerateSecondaryColor(Color primary, int seed)
    {
        Color.RGBToHSV(primary, out var hue, out var saturation, out var value);
        hue = Mathf.Repeat(hue + RandomUtil.Range(-12, 13, seed, 18) / 100f, 1f);
        saturation = Mathf.Clamp01(saturation + RandomUtil.Range(-20, 21, seed, 19) / 100f);
        value = Mathf.Clamp01(value + RandomUtil.Range(-15, 16, seed, 20) / 100f);

        return EnsureMinimumAlpha(Color.HSVToRGB(hue, saturation, value), seed, 21);
    }

    private Color EnsureMinimumAlpha(Color color, int seed, int salt)
    {
        color.a = Mathf.Max(_minLiquidAlpha, RandomUtil.Range(45, 90, seed, salt) / 100f);
        return color;
    }

    [Serializable]
    private class BiomeIngredientPoolConfig
    {
        public BiomeType BiomeType;
        [Min(0)] public int Count = 8;
        public string NamePrefix;
        public Color BaseColor = Color.white;
        [Range(0f, 1f)] public float BaseColorWeight = 0.35f;
    }

    [Serializable]
    private class IngredientNameDictionary
    {
        public string[] Purple = Array.Empty<string>();
        public string[] Yellow = Array.Empty<string>();
        public string[] Red = Array.Empty<string>();
    }
}
