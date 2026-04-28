using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MinimapManager : MonoBehaviour, IProgressBootable
{
    public static MinimapManager Instance { get; private set; }

    [SerializeField] private int _bootSequenceNumber = 5;
    [SerializeField] private PreGeneratorBoot _preGenerator;
    [SerializeField] private GoalManager _goalManager;
    [SerializeField, Min(16)] private int _textureSize = 128;
    [SerializeField, Min(1)] private int _rowsPerFrame = 8;
    [SerializeField] private bool _drawRegions;
    [SerializeField] private bool _drawBorders;
    [SerializeField] private bool _drawObjects;
    [SerializeField] private bool _drawChunkGrid = true;
    [SerializeField] private FilterMode _filterMode = FilterMode.Point;

    public readonly UnityEvent<Texture2D> OnTextureReady = new();
    public readonly UnityEvent<int?> OnRouteTargetChanged = new();

    public int BootSequenceNumber => _bootSequenceNumber;
    public Texture2D CurrentTexture { get; private set; }
    public Texture2D RegionTexture { get; private set; }
    public Texture2D BiomeTexture { get; private set; }
    public MinimapBaseMapMode CurrentMode { get; private set; } = MinimapBaseMapMode.Regions;
    public IReadOnlyList<int> RegionIdsByPixel => _regionIdsByPixel;
    public int TextureSize => _textureSize;
    public bool IsGenerating { get; private set; }
    public IReadOnlyList<MinimapObjectInfo> Objects => _objects;
    public int? RouteTargetObjectId { get; private set; }

    private Coroutine _generationRoutine;
    private int[] _regionIdsByPixel;
    private readonly Dictionary<int, Texture2D> _regionHighlightTextures = new();
    private readonly List<MinimapObjectInfo> _objects = new();
    private readonly Dictionary<int, MinimapObjectInfo> _objectsById = new();

    public void Boot()
    {
        if (TryRegisterInstance())
            Generate();
    }

    public IEnumerator BootRoutine(Action<BootProgress> onProgress)
    {
        if (!TryRegisterInstance())
            yield break;

        onProgress?.Invoke(new BootProgress(0f, "Generating minimap"));

        yield return GenerateRoutine(progress =>
        {
            onProgress?.Invoke(new BootProgress(progress.Value, progress.Message));
        });

        onProgress?.Invoke(new BootProgress(1f, "Minimap generated"));
        yield return null;
    }

    public void Generate()
    {
        if (!TryRegisterInstance())
            return;

        if (_generationRoutine != null)
            StopCoroutine(_generationRoutine);

        _generationRoutine = StartCoroutine(GenerateRoutine(null));
    }

    public IEnumerator GenerateRoutine(Action<MinimapGenerationProgress> onProgress)
    {
        if (_preGenerator == null)
            _preGenerator = FindFirstObjectByType<PreGeneratorBoot>();

        if (_goalManager == null)
            _goalManager = FindFirstObjectByType<GoalManager>();

        if (_preGenerator == null || _preGenerator.currentData == null)
        {
            Debug.LogWarning($"{nameof(MinimapManager)} requires ready {nameof(PreGeneratorBoot)} data.");
            yield break;
        }

        IsGenerating = true;
        MinimapTextureSetResult generatedResult = default;

        yield return MinimapUtil.CreateTextureSetRoutine(
            _preGenerator.currentData,
            GetTextureSetOptions(),
            result => generatedResult = result,
            onProgress
        );

        DestroyGeneratedTextures();

        ClearRegionHighlightTextureCache();
        RegionTexture = generatedResult.RegionTexture;
        BiomeTexture = generatedResult.BiomeTexture;
        _regionIdsByPixel = generatedResult.RegionIdsByPixel;
        BuildObjectIndex(_preGenerator.currentData);
        SetBaseMapMode(CurrentMode, false);
        OnTextureReady.Invoke(CurrentTexture);
        IsGenerating = false;
        _generationRoutine = null;
    }

    public bool TryGetRegionId(Vector2 normalizedMapPoint, out int regionId)
    {
        regionId = 0;

        if (_regionIdsByPixel == null || _regionIdsByPixel.Length == 0)
            return false;

        if (normalizedMapPoint.x < 0f || normalizedMapPoint.x > 1f || normalizedMapPoint.y < 0f || normalizedMapPoint.y > 1f)
            return false;

        var textureSize = Mathf.Max(1, _textureSize);
        var x = Mathf.Clamp(Mathf.FloorToInt(normalizedMapPoint.x * textureSize), 0, textureSize - 1);
        var y = Mathf.Clamp(Mathf.FloorToInt(normalizedMapPoint.y * textureSize), 0, textureSize - 1);
        var index = y * textureSize + x;

        if (index < 0 || index >= _regionIdsByPixel.Length)
            return false;

        regionId = _regionIdsByPixel[index];
        return true;
    }

    public void SetBaseMapMode(MinimapBaseMapMode mode)
    {
        SetBaseMapMode(mode, true);
    }

    public Texture2D GetBaseTexture(MinimapBaseMapMode mode)
    {
        return mode == MinimapBaseMapMode.Biomes ? BiomeTexture : RegionTexture;
    }

    public bool TryGetObject(int stableId, out MinimapObjectInfo info)
    {
        return _objectsById.TryGetValue(stableId, out info);
    }

    public bool TrySetRouteTarget(int stableId)
    {
        if (!TryGetObject(stableId, out _))
            return false;

        RouteTargetObjectId = stableId;
        OnRouteTargetChanged.Invoke(RouteTargetObjectId);
        return true;
    }

    public void ClearRouteTarget()
    {
        if (!RouteTargetObjectId.HasValue)
            return;

        RouteTargetObjectId = null;
        OnRouteTargetChanged.Invoke(null);
    }

    public Vector2 WorldToNormalizedMapPoint(Vector2 worldPoint)
    {
        var worldSize = Mathf.Max(1f, WorldParameters.WorldSize);
        return new Vector2(
            Mathf.Clamp01(worldPoint.x / worldSize),
            Mathf.Clamp01(worldPoint.y / worldSize)
        );
    }

    public Vector2 WorldToNormalizedMapPoint(Vector3 worldPoint)
    {
        return WorldToNormalizedMapPoint(new Vector2(worldPoint.x, worldPoint.z));
    }

    public Texture2D GetRegionHighlightTexture(int regionId, Color32 color)
    {
        if (_regionHighlightTextures.TryGetValue(regionId, out var texture) && texture != null)
            return texture;

        texture = MinimapUtil.CreateRegionHighlightTexture(_regionIdsByPixel, Mathf.Max(16, _textureSize), regionId, color);
        _regionHighlightTextures[regionId] = texture;
        return texture;
    }

    public Texture2D CreateRegionHighlightTexture(IEnumerable<int> regionIds, Color32 color)
    {
        return MinimapUtil.CreateRegionHighlightTexture(_regionIdsByPixel, Mathf.Max(16, _textureSize), regionIds, color);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        ClearRegionHighlightTextureCache();
        DestroyGeneratedTextures();
    }

    private bool TryRegisterInstance()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"Multiple {nameof(MinimapManager)} instances found. Using {Instance.name}, disabling {name}.");
            enabled = false;
            return false;
        }

        Instance = this;
        return true;
    }

    private void SetBaseMapMode(MinimapBaseMapMode mode, bool notify)
    {
        CurrentMode = mode;
        CurrentTexture = GetBaseTexture(mode);

        if (notify && CurrentTexture != null)
            OnTextureReady.Invoke(CurrentTexture);
    }

    private void ClearRegionHighlightTextureCache()
    {
        foreach (var texture in _regionHighlightTextures.Values)
        {
            if (texture != null)
                Destroy(texture);
        }

        _regionHighlightTextures.Clear();
    }

    private void DestroyGeneratedTextures()
    {
        if (RegionTexture != null)
            Destroy(RegionTexture);

        if (BiomeTexture != null && BiomeTexture != RegionTexture)
            Destroy(BiomeTexture);

        RegionTexture = null;
        BiomeTexture = null;
        CurrentTexture = null;
    }

    private void BuildObjectIndex(PreGeneratorData data)
    {
        _objects.Clear();
        _objectsById.Clear();

        var goalNamesByObjectId = BuildGoalNamesByObjectId();
        var buildings = data?.Get<List<BuildingData>>();
        var structures = data?.Get<List<StructureData>>();

        if (buildings != null)
        {
            for (var i = 0; i < buildings.Count; i++)
            {
                var building = buildings[i];

                if (building == null)
                    continue;

                AddObject(new MinimapObjectInfo(
                    building.stableId,
                    MinimapObjectKind.Building,
                    PropType.Building,
                    building.biomeType,
                    building.biomeRegionId,
                    building.position,
                    GetGoalNames(goalNamesByObjectId, building.stableId)
                ));
            }
        }

        if (structures == null)
            return;

        for (var i = 0; i < structures.Count; i++)
        {
            var structure = structures[i];

            if (structure == null)
                continue;

            AddObject(new MinimapObjectInfo(
                structure.stableId,
                MinimapObjectKind.Structure,
                structure.propType,
                structure.biomeType,
                structure.biomeRegionId,
                structure.position,
                GetGoalNames(goalNamesByObjectId, structure.stableId)
            ));
        }
    }

    private void AddObject(MinimapObjectInfo info)
    {
        _objects.Add(info);

        if (_objectsById.TryAdd(info.StableId, info))
            return;

        var existing = _objectsById[info.StableId];
        Debug.LogError(
            $"Duplicate minimap object stable ID {info.StableId}. " +
            $"Existing: {existing.Kind}/{existing.PropType} at {existing.Position}. " +
            $"Duplicate: {info.Kind}/{info.PropType} at {info.Position}. " +
            "Route selection, goals and prop delta persistence need globally unique stable IDs."
        );
    }

    private Dictionary<int, List<string>> BuildGoalNamesByObjectId()
    {
        var result = new Dictionary<int, List<string>>();

        if (_goalManager == null || _goalManager.Goals == null)
            return result;

        foreach (var goal in _goalManager.Goals)
        {
            if (goal == null)
                continue;

            var targetId = GetGoalTargetId(goal);

            if (!targetId.HasValue)
                continue;

            if (!result.TryGetValue(targetId.Value, out var goalNames))
            {
                goalNames = new List<string>();
                result[targetId.Value] = goalNames;
            }

            goalNames.Add(goal.DisplayName);
        }

        return result;
    }

    private static int? GetGoalTargetId(IGoal goal)
    {
        switch (goal)
        {
            case BurnSpiritGoal burnGoal:
                return burnGoal.FurnaceId;
            case HoldSpiritGoal holdGoal:
                return holdGoal.CageId;
            case DeliverEnergyGoal deliverGoal:
                return deliverGoal.FunnelId;
            default:
                return null;
        }
    }

    private static IReadOnlyList<string> GetGoalNames(Dictionary<int, List<string>> goalNamesByObjectId, int stableId)
    {
        return goalNamesByObjectId.TryGetValue(stableId, out var names)
            ? names
            : Array.Empty<string>();
    }

    private MinimapTextureSetOptions GetTextureSetOptions()
    {
        return new MinimapTextureSetOptions
        {
            textureSize = _textureSize,
            rowsPerFrame = _rowsPerFrame,
            drawRegionBorders = _drawBorders,
            drawBiomeRegionBorders = true,
            drawObjects = _drawObjects,
            drawChunkGrid = _drawChunkGrid,
            filterMode = _filterMode,
        };
    }
}

public enum MinimapBaseMapMode
{
    Regions,
    Biomes,
}

public enum MinimapObjectKind
{
    Building,
    Structure,
}

public sealed class MinimapObjectInfo
{
    public int StableId { get; }
    public MinimapObjectKind Kind { get; }
    public PropType PropType { get; }
    public BiomeType BiomeType { get; }
    public int RegionId { get; }
    public Vector2 Position { get; }
    public IReadOnlyList<string> GoalNames { get; }

    public MinimapObjectInfo(
        int stableId,
        MinimapObjectKind kind,
        PropType propType,
        BiomeType biomeType,
        int regionId,
        Vector2 position,
        IReadOnlyList<string> goalNames)
    {
        StableId = stableId;
        Kind = kind;
        PropType = propType;
        BiomeType = biomeType;
        RegionId = regionId;
        Position = position;
        GoalNames = goalNames ?? Array.Empty<string>();
    }
}
