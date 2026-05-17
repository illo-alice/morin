using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class ChunkStreamer : MonoBehaviour, IRoutineBootable
{
    private const int SafetyChunkBorder = 1;

    [SerializeField] private int _bootSequenceNumber = 5;
    [SerializeField] private Transform _player;
    [SerializeField] private Material[] _biomeMaterials;
    [SerializeField] private bool _useMeshColliders = true;
    [SerializeField] private int _cacheExtraChunkMargin = 3;
    [SerializeField] private ChunkStreamingBarrier _streamingBarrier;

    private readonly Dictionary<Vector2Int, ChunkData> _chunks = new();
    private readonly Dictionary<Vector2Int, ProceduralWorkHandle> _chunkWorkHandles = new();
    private Vector2Int _currentChunk = new(-1, -1);

    public Vector2Int CurrentChunk => _currentChunk;

    public void SaveLoadedPropDeltas()
    {
        foreach (var chunkData in _chunks.Values)
        {
            if (chunkData?.propsRoot != null)
                ProceduralPropDeltaUtility.SaveAllUnder(chunkData.propsRoot);
        }
    }

    public void SetPlayer(Transform transform)
    {
        _player = transform;

        if (_player == null || !WorldParameters.IsInitialized)
            return;

        _currentChunk = ChunkUtil.PointToChunkIndex(new Vector2(_player.position.x, _player.position.z));
        UpdateChunks();
    }

    public IEnumerator PreparePlayerStartRoutine(Transform player, Action<BootProgress> onProgress)
    {
        onProgress?.Invoke(new BootProgress(0f, "Preparing player streaming"));

        _player = player;

        if (_player == null || !WorldParameters.IsInitialized)
        {
            onProgress?.Invoke(new BootProgress(1f, "Player streaming ready"));
            yield break;
        }

        _currentChunk = ChunkUtil.PointToChunkIndex(new Vector2(_player.position.x, _player.position.z));

        var chunkRoutine = StreamOrUpdateChunkRoutine(_currentChunk, () => false);

        while (chunkRoutine.MoveNext())
            yield return null;

        if (_chunks.TryGetValue(_currentChunk, out var chunkData) && IsChunkFullyReady(chunkData))
        {
            Physics.SyncTransforms();
            UpdateChunks();
        }
        else
        {
            Debug.LogError($"{nameof(ChunkStreamer)} failed to prepare player start chunk {_currentChunk.x}:{_currentChunk.y}.", this);
        }

        onProgress?.Invoke(new BootProgress(1f, "Player streaming ready"));
        yield return null;
    }

    public void Update()
    {
        if (!IsBootCompleted() || _player == null || !WorldParameters.IsInitialized)
            return;

        var playerPoint = new Vector2(_player.position.x, _player.position.z);
        var chunkId = ChunkUtil.PointToChunkIndex(playerPoint);

        if (chunkId != _currentChunk)
        {
            _currentChunk = chunkId;
            UpdateChunks();
        }
    }

    private void UpdateChunks()
    {
        var requiredChunks = GetRequiredChunks(_currentChunk, WorldParameters.ViewDistance);
        var chunksToUnload = new List<Vector2Int>();

        foreach (var chunk in _chunks.Keys)
        {
            if (!requiredChunks.Contains(chunk))
                chunksToUnload.Add(chunk);
        }

        for (var i = 0; i < chunksToUnload.Count; i++)
            UnloadChunk(chunksToUnload[i]);

        var orderedRequiredChunks = new List<Vector2Int>(requiredChunks);
        orderedRequiredChunks.Sort(CompareChunkUpdatePriority);

        foreach (var chunk in orderedRequiredChunks)
            QueueChunkUpdate(chunk);

        TrimProceduralCaches();
        RefreshStreamingBarrier();
    }

    private void QueueChunkUpdate(Vector2Int chunk)
    {
        if (_chunkWorkHandles.ContainsKey(chunk))
            return;

        ProceduralWorkHandle handle = null;
        handle = ProceduralWorkScheduler.Enqueue(StreamOrUpdateChunkRoutine(chunk, () => handle == null || handle.IsCancelled));
        handle.Completed += () =>
        {
            if (_chunkWorkHandles.TryGetValue(chunk, out var currentHandle) && currentHandle == handle)
                _chunkWorkHandles.Remove(chunk);
        };
        _chunkWorkHandles.Add(chunk, handle);
    }

    private HashSet<Vector2Int> GetRequiredChunks(Vector2Int center, int viewDistance)
    {
        var result = new HashSet<Vector2Int>();
        viewDistance = Mathf.Max(0, viewDistance);

        for (var x = center.x - viewDistance; x <= center.x + viewDistance; x++)
        for (var y = center.y - viewDistance; y <= center.y + viewDistance; y++)
        {
            var chunk = new Vector2Int(x, y);

            if (IsChunkInsideWorld(chunk))
                result.Add(chunk);
        }

        AddSafetyBorderChunks(result);
        return result;
    }

    private void AddSafetyBorderChunks(HashSet<Vector2Int> chunks)
    {
        if (chunks.Count == 0)
            return;

        var worldLastChunk = WorldParameters.WorldDimension - 1;
        var safetyChunks = new List<Vector2Int>();

        foreach (var chunk in chunks)
        {
            if (chunk.x == 0)
                safetyChunks.Add(new Vector2Int(chunk.x - SafetyChunkBorder, chunk.y));

            if (chunk.x == worldLastChunk)
                safetyChunks.Add(new Vector2Int(chunk.x + SafetyChunkBorder, chunk.y));

            if (chunk.y == 0)
                safetyChunks.Add(new Vector2Int(chunk.x, chunk.y - SafetyChunkBorder));

            if (chunk.y == worldLastChunk)
                safetyChunks.Add(new Vector2Int(chunk.x, chunk.y + SafetyChunkBorder));

            if (chunk.x == 0 && chunk.y == 0)
                safetyChunks.Add(new Vector2Int(chunk.x - SafetyChunkBorder, chunk.y - SafetyChunkBorder));

            if (chunk.x == 0 && chunk.y == worldLastChunk)
                safetyChunks.Add(new Vector2Int(chunk.x - SafetyChunkBorder, chunk.y + SafetyChunkBorder));

            if (chunk.x == worldLastChunk && chunk.y == 0)
                safetyChunks.Add(new Vector2Int(chunk.x + SafetyChunkBorder, chunk.y - SafetyChunkBorder));

            if (chunk.x == worldLastChunk && chunk.y == worldLastChunk)
                safetyChunks.Add(new Vector2Int(chunk.x + SafetyChunkBorder, chunk.y + SafetyChunkBorder));
        }

        for (var i = 0; i < safetyChunks.Count; i++)
        {
            if (IsChunkStreamable(safetyChunks[i]))
                chunks.Add(safetyChunks[i]);
        }
    }

    private IEnumerator StreamOrUpdateChunkRoutine(Vector2Int index, System.Func<bool> isCanceled)
    {
        if (isCanceled() || !IsChunkRequired(index))
            yield break;

        if (!_chunks.TryGetValue(index, out var chunkData))
        {
            chunkData = new ChunkData(index, transform);
            chunkData.meshRenderer.sharedMaterials = GetBiomeMaterials();
            _chunks.Add(index, chunkData);
            PersistentWorldObjectUtility.RegisterLoadedChunkRoot(index, chunkData.worldObjectsRoot);

            yield return null;
        }

        var lodRoutine = ApplyChunkLodRoutine(chunkData, isCanceled);

        while (lodRoutine.MoveNext())
            yield return null;

        if (isCanceled())
            yield break;

        var propsRoutine = SpawnPropsRoutine(chunkData, isCanceled);

        while (propsRoutine.MoveNext())
            yield return null;
    }

    private IEnumerator SpawnPropsRoutine(ChunkData chunkData, System.Func<bool> isCanceled)
    {
        if (chunkData.propsSpawned)
            yield break;

        chunkData.propsSpawned = true;

        if (!IsChunkInsideWorld(chunkData.index))
            yield break;

        ProceduralSpawnInstance[] props = null;
        var propsRoutine = ChunkUtil.GetPropsByChunkIdRoutine(chunkData.index, value => props = value, isCanceled);

        while (propsRoutine.MoveNext())
            yield return null;

        if (isCanceled() || props == null)
            yield break;

        chunkData.StoreProps(props);

        for (var i = 0; i < props.Length; i++)
        {
            if (isCanceled())
                yield break;

            var prop = props[i];

            if (prop.Prefab == null)
                continue;

            var height = ChunkUtil.GetTerrainHeightByWorldPoint(prop.position);
            var position = new Vector3(prop.position.x, height, prop.position.y);
            var yRotation = prop.IsBuilding
                ? 0f
                : RandomUtil.Value01(
                    WorldParameters.Seed,
                    chunkData.index.x,
                    chunkData.index.y,
                    prop.stableId,
                    7001
                ) * 360f;
            var rotation = prop.Prefab.transform.rotation * Quaternion.Euler(0f, yRotation, 0f);

            var instance = Instantiate(prop.Prefab, position, rotation, chunkData.propsRoot);
            ProceduralPropDeltaUtility.InitializePropInstance(instance, chunkData.index, prop.stableId);
            StructureRuntimeBootstrap.Initialize(instance, prop, chunkData);
            InitializeBuildings(instance, chunkData);

            yield return null;
        }
    }

    private static void InitializeBuildings(GameObject propInstance, ChunkData chunkData)
    {
        if (propInstance == null || chunkData == null)
            return;

        var buildings = propInstance.GetComponentsInChildren<Building>(true);

        for (var i = 0; i < buildings.Length; i++)
            buildings[i].Initialize(chunkData);
    }

    private IEnumerator ApplyChunkLodRoutine(ChunkData chunkData, System.Func<bool> isCanceled)
    {
        var resolution = GetResolutionForChunk(chunkData.index);

        if (chunkData.currentResolution == resolution)
            yield break;

        if (chunkData.TryGetMesh(resolution, out var cachedMesh))
        {
            ApplyChunkMesh(chunkData, cachedMesh, resolution);
            yield break;
        }

        Mesh mesh = null;
        var meshRoutine = ChunkUtil.CreateTerrainMeshByChunkIdRoutine(chunkData.index, resolution, value => mesh = value, isCanceled);

        while (meshRoutine.MoveNext())
            yield return null;

        if (isCanceled() || mesh == null)
            yield break;

        chunkData.StoreMesh(resolution, mesh);
        ApplyChunkMesh(chunkData, mesh, resolution);
    }

    private void ApplyChunkMesh(ChunkData chunkData, Mesh mesh, int resolution)
    {
        chunkData.currentResolution = resolution;
        chunkData.meshFilter.sharedMesh = mesh;

        if (_useMeshColliders)
            chunkData.meshCollider.sharedMesh = mesh;
        else
            chunkData.meshCollider.sharedMesh = null;

        RefreshStreamingBarrier();
    }

    private void UnloadChunk(Vector2Int chunk)
    {
        if (_chunkWorkHandles.Remove(chunk, out var handle))
            handle.Cancel();

        if (!_chunks.Remove(chunk, out var chunkData))
            return;

        chunkData.Destroy();
    }

    private int GetResolutionForChunk(Vector2Int chunk)
    {
        var distance = Mathf.Max(
            Mathf.Abs(chunk.x - _currentChunk.x),
            Mathf.Abs(chunk.y - _currentChunk.y)
        );

        return WorldParameters.GetTerrainLodResolution(distance);
    }

    private int CompareChunkUpdatePriority(Vector2Int first, Vector2Int second)
    {
        var firstDistance = GetChunkDistance(first);
        var secondDistance = GetChunkDistance(second);

        if (firstDistance != secondDistance)
            return firstDistance.CompareTo(secondDistance);

        var firstSqrDistance = (first - _currentChunk).sqrMagnitude;
        var secondSqrDistance = (second - _currentChunk).sqrMagnitude;

        return firstSqrDistance.CompareTo(secondSqrDistance);
    }

    private int GetChunkDistance(Vector2Int chunk)
    {
        return Mathf.Max(
            Mathf.Abs(chunk.x - _currentChunk.x),
            Mathf.Abs(chunk.y - _currentChunk.y)
        );
    }

    private bool IsChunkRequired(Vector2Int chunk)
    {
        if (!IsChunkStreamable(chunk))
            return false;

        var viewDistance = Mathf.Max(0, WorldParameters.ViewDistance);

        if (IsChunkInsideWorld(chunk))
        {
            return Mathf.Abs(chunk.x - _currentChunk.x) <= viewDistance &&
                   Mathf.Abs(chunk.y - _currentChunk.y) <= viewDistance;
        }

        var worldLastChunk = WorldParameters.WorldDimension - 1;
        var xIsNegativeSafetyBorder = chunk.x == -SafetyChunkBorder;
        var xIsSafetyBorder = chunk.x == WorldParameters.WorldDimension;
        var yIsNegativeSafetyBorder = chunk.y == -SafetyChunkBorder;
        var yIsSafetyBorder = chunk.y == WorldParameters.WorldDimension;
        var xNegativeBorderRequired = _currentChunk.x - viewDistance <= 0;
        var xBorderRequired = _currentChunk.x + viewDistance >= worldLastChunk;
        var yNegativeBorderRequired = _currentChunk.y - viewDistance <= 0;
        var yBorderRequired = _currentChunk.y + viewDistance >= worldLastChunk;
        var yInsideView = chunk.y >= _currentChunk.y - viewDistance && chunk.y <= _currentChunk.y + viewDistance;
        var xInsideView = chunk.x >= _currentChunk.x - viewDistance && chunk.x <= _currentChunk.x + viewDistance;
        var xBorderMatches = (xIsNegativeSafetyBorder && xNegativeBorderRequired) || (xIsSafetyBorder && xBorderRequired);
        var yBorderMatches = (yIsNegativeSafetyBorder && yNegativeBorderRequired) || (yIsSafetyBorder && yBorderRequired);

        if ((xIsNegativeSafetyBorder || xIsSafetyBorder) && (yIsNegativeSafetyBorder || yIsSafetyBorder))
            return xBorderMatches && yBorderMatches;

        if (xIsNegativeSafetyBorder || xIsSafetyBorder)
            return xBorderMatches && yInsideView;

        if (yIsNegativeSafetyBorder || yIsSafetyBorder)
            return yBorderMatches && xInsideView;

        return false;
    }

    private void TrimProceduralCaches()
    {
        var cacheDistance = Mathf.Max(0, WorldParameters.ViewDistance) + Mathf.Max(2, _cacheExtraChunkMargin);
        ChunkUtil.TrimCachesAround(_currentChunk, cacheDistance);
    }

    private Material[] GetBiomeMaterials()
    {
        var materials = new Material[BiomeTypeEnum.Count];

        for (var i = 0; i < materials.Length; i++)
        {
            if (_biomeMaterials != null && i < _biomeMaterials.Length)
                materials[i] = _biomeMaterials[i];
        }

        return materials;
    }

    private bool IsChunkInsideWorld(Vector2Int chunk)
    {
        return chunk.x >= 0 &&
               chunk.y >= 0 &&
               chunk.x < WorldParameters.WorldDimension &&
               chunk.y < WorldParameters.WorldDimension;
    }

    private bool IsChunkStreamable(Vector2Int chunk)
    {
        var streamableDimension = WorldParameters.WorldDimension + SafetyChunkBorder;

        return chunk.x >= -SafetyChunkBorder &&
               chunk.y >= -SafetyChunkBorder &&
               chunk.x < streamableDimension &&
               chunk.y < streamableDimension;
    }

    public int BootSequenceNumber => _bootSequenceNumber;
    public IEnumerator Boot(Action<BootProgress> onProgress)
    {
        if (!WorldParameters.IsInitialized)
        {
            onProgress?.Invoke(new BootProgress(1f, "Chunk generation skipped"));
            yield break;
        }

        var bootChunk = GetBootChunkIndex();
        _currentChunk = bootChunk;

        onProgress?.Invoke(new BootProgress(0f, $"Preparing chunk {bootChunk.x}:{bootChunk.y}"));
        yield return null;

        var chunkRoutine = StreamOrUpdateChunkRoutine(bootChunk, () => false);

        onProgress?.Invoke(new BootProgress(0.25f, $"Generating chunk {bootChunk.x}:{bootChunk.y}"));

        while (chunkRoutine.MoveNext())
            yield return null;

        if (!_chunks.TryGetValue(bootChunk, out var chunkData) || !IsChunkFullyReady(chunkData))
        {
            Debug.LogError($"{nameof(ChunkStreamer)} failed to fully generate boot chunk {bootChunk.x}:{bootChunk.y}.", this);
            onProgress?.Invoke(new BootProgress(1f, "Chunk generation failed"));
            yield break;
        }

        Physics.SyncTransforms();
        onProgress?.Invoke(new BootProgress(1f, $"Chunk {bootChunk.x}:{bootChunk.y} ready"));
        yield return null;
    }

    private Vector2Int GetBootChunkIndex()
    {
        if (PlayerTransformSaveAdapter.TryGetSavedPosition(out var savedPlayerPosition))
            return ChunkUtil.PointToChunkIndex(new Vector2(savedPlayerPosition.x, savedPlayerPosition.z));

        return WorldParameters.CentralChunk;
    }

    private static bool IsChunkFullyReady(ChunkData chunkData)
    {
        if (chunkData == null ||
            chunkData.meshFilter == null ||
            chunkData.meshFilter.sharedMesh == null ||
            chunkData.meshCollider == null ||
            chunkData.meshCollider.sharedMesh == null ||
            !chunkData.propsSpawned)
        {
            return false;
        }

        var structures = chunkData.propsRoot.GetComponentsInChildren<StructureRoot>(true);

        for (var i = 0; i < structures.Length; i++)
            if (!structures[i].IsInitialized)
                return false;

        var buildings = chunkData.propsRoot.GetComponentsInChildren<Building>(true);

        for (var i = 0; i < buildings.Length; i++)
            if (!buildings[i].IsBooted)
                return false;

        return true;
    }

    private static bool IsBootCompleted()
    {
        return !G.TryGet<IBootProgressSource>(out var progressSource) || progressSource.IsFinished;
    }

    private void EnsureStreamingBarrier()
    {
        if (_streamingBarrier != null)
            return;

        _streamingBarrier = GetComponentInChildren<ChunkStreamingBarrier>(true);

        if (_streamingBarrier != null)
            return;

        var barrierObject = new GameObject("Chunk Streaming Barrier");
        barrierObject.transform.SetParent(transform, false);
        _streamingBarrier = barrierObject.AddComponent<ChunkStreamingBarrier>();
    }

    public void RefreshStreamingBarrier()
    {
        EnsureStreamingBarrier();
        _streamingBarrier.Refresh(_chunks);
    }

    public IEnumerator PrepareBootBarrierRoutine(Action<BootProgress> onProgress)
    {
        if (!WorldParameters.IsInitialized)
        {
            onProgress?.Invoke(new BootProgress(1f, "Streaming barrier skipped"));
            yield break;
        }

        var bootChunk = GetBootChunkIndex();
        _currentChunk = bootChunk;

        onProgress?.Invoke(new BootProgress(0f, $"Preparing barrier for chunk {bootChunk.x}:{bootChunk.y}"));
        RefreshStreamingBarrier();

        onProgress?.Invoke(new BootProgress(1f, $"Barrier for chunk {bootChunk.x}:{bootChunk.y} ready"));
        yield return null;
    }
}
