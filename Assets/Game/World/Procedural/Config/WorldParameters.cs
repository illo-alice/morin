using UnityEngine;

public static class WorldParameters
{
    public static bool IsInitialized => WorldConfigBoot.Instance != null && WorldConfigBoot.Instance.Config != null;
    public static WorldConfig Config => RequireConfig();
    public static int Seed => RequireConfig().seedFromConfig ? RequireConfig().Seed : runtimeSeed;
    public static int ChunkSize => RequireConfig().ChunkSize;
    public static int WorldDimension => RequireConfig().WorldDimension;
    public static int ViewDistance => RequireConfig().ViewDistance;
    public static int BiomeRegionSizeInChunks => RequireConfig().BiomeRegionSizeInChunks;
    public static int BiomeVoronoiSearchRadius => RequireConfig().BiomeVoronoiSearchRadius;
    public static int BuildingEnergyCountMin => RequireConfig().BuildingEnergyCountMin;
    public static int BuildingEnergyCountMax => RequireConfig().BuildingEnergyCountMax;
    public static int GoalCount => RequireConfig().GoalCount;
    public static int RegionEnergyTransportCostMinCents => RequireConfig().RegionEnergyTransportCostMinCents;
    public static int RegionEnergyTransportCostMaxCents => RequireConfig().RegionEnergyTransportCostMaxCents;
    public static float TerrainHeightAmplitude => RequireConfig().TerrainHeightAmplitude;
    public static float TerrainHeightOffset => RequireConfig().TerrainHeightOffset;
    public static float TerrainNoiseScale => RequireConfig().TerrainNoiseScale;
    public static int TerrainNoiseOctaves => RequireConfig().TerrainNoiseOctaves;
    public static float TerrainNoisePersistence => RequireConfig().TerrainNoisePersistence;
    public static float TerrainNoiseLacunarity => RequireConfig().TerrainNoiseLacunarity;
    public static float TerrainSkirtDepth => RequireConfig().TerrainSkirtDepth;
    public static EnergyVector FurnaceEnergyCostPerSpiritMin => RequireConfig().FurnaceEnergyCostPerSpiritMin;
    public static EnergyVector FurnaceEnergyCostPerSpiritMax => RequireConfig().FurnaceEnergyCostPerSpiritMax;
    public static EnergyVector CageEnergyCostPerSpiritSecondMin => RequireConfig().CageEnergyCostPerSpiritSecondMin;
    public static EnergyVector CageEnergyCostPerSpiritSecondMax => RequireConfig().CageEnergyCostPerSpiritSecondMax;
    public static int WorldSize => ChunkSize * WorldDimension;
    public static Vector2Int CentralChunk => new(WorldDimension / 2, WorldDimension / 2);
    public static Vector2 CentralPoint => new(CentralChunk.x * ChunkSize + ChunkSize / 2, CentralChunk.y * ChunkSize + ChunkSize / 2);
    public static int runtimeSeed;
    
    public static void Initialize(WorldConfig config)
    {
        CMS.Initialize(config != null ? config.Content : null);
        ChunkUtil.ClearCaches();
        PropDeltaStore.Clear();
        PersistentWorldObjectUtility.Clear();
        ProceduralWorkScheduler.ResetRuntimeState();
    }

    public static int GetTerrainLodResolution(int chunkDistance)
    {
        return RequireConfig().GetTerrainLodResolution(chunkDistance);
    }

    public static MobLevelChance[] GetBuildingMobLevelChances(Zone zone)
    {
        return RequireConfig().GetBuildingMobLevelChances(zone);
    }

    private static WorldConfig RequireConfig()
    {
        var config = WorldConfigBoot.Instance != null ? WorldConfigBoot.Instance.Config : null;

        if (config == null)
            throw new System.InvalidOperationException($"{nameof(WorldParameters)} must be initialized with {nameof(WorldConfig)} before use.");

        return config;
    }
}
