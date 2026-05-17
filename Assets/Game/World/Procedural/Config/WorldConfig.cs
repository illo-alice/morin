using System;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "WorldConfig", menuName = "Procedural/World Config")]
public class WorldConfig : ScriptableObject
{
    [SerializeField] private int _seed = 123;
    [SerializeField] private int _chunkSize = 64;
    [SerializeField] private int _worldDimension = 10;
    [SerializeField] private int _viewDistance = 2;
    [SerializeField] private int[] _terrainLodResolutions = { 64, 64, 16 };
    [SerializeField] private int _biomeRegionSizeInChunks = 4;
    [SerializeField] private int _biomeVoronoiSearchRadius = 2;
    [SerializeField] private int _buildingEnergyCountMin = 1;
    [SerializeField] private int _buildingEnergyCountMax = 6;
    [SerializeField] private int _goalCount = 6;
    [SerializeField, Min(0)] private int _regionEnergyTransportCostMinCents = 5;
    [SerializeField, Min(0)] private int _regionEnergyTransportCostMaxCents = 25;
    [SerializeField] private float _terrainHeightAmplitude = 8f;
    [SerializeField] private float _terrainHeightOffset;
    [SerializeField] private float _terrainNoiseScale = 120f;
    [SerializeField] private int _terrainNoiseOctaves = 4;
    [SerializeField] private float _terrainNoisePersistence = 0.5f;
    [SerializeField] private float _terrainNoiseLacunarity = 2f;
    [SerializeField] private float _terrainSkirtDepth = 12f;
    [SerializeField] private EnergyVector _furnaceEnergyCostPerSpiritMin = EnergyVector.FromCents(10, 0, 0);
    [SerializeField] private EnergyVector _furnaceEnergyCostPerSpiritMax = EnergyVector.FromCents(50, 0, 0);
    [SerializeField] private EnergyVector _cageEnergyCostPerSpiritSecondMin = EnergyVector.FromCents(1, 0, 0);
    [SerializeField] private EnergyVector _cageEnergyCostPerSpiritSecondMax = EnergyVector.FromCents(10, 0, 0);
    [FormerlySerializedAs("_contentDatabase")]
    [SerializeField] private CMS _cms;
    [SerializeField] private ZoneMobLevelChances[] _buildingMobLevelChances =
    {
        new ZoneMobLevelChances(
            Zone.Easy,
            new[]
            {
                new MobLevelChance(MobLevel.Weak, 50),
                new MobLevelChance(MobLevel.Normal, 30),
                new MobLevelChance(MobLevel.Strong, 20),
            }
        ),
        new ZoneMobLevelChances(
            Zone.Normal,
            new[]
            {
                new MobLevelChance(MobLevel.Weak, 25),
                new MobLevelChance(MobLevel.Normal, 50),
                new MobLevelChance(MobLevel.Strong, 25),
            }
        ),
        new ZoneMobLevelChances(
            Zone.Hard,
            new[]
            {
                new MobLevelChance(MobLevel.Weak, 10),
                new MobLevelChance(MobLevel.Normal, 30),
                new MobLevelChance(MobLevel.Strong, 60),
            }
        ),
    };

    public bool seedFromConfig;
    public int Seed => _seed;
    public int ChunkSize => Mathf.Max(1, _chunkSize);
    public int WorldDimension => Mathf.Max(1, _worldDimension);
    public int ViewDistance => Mathf.Max(0, _viewDistance);
    public int BiomeRegionSizeInChunks => Mathf.Max(1, _biomeRegionSizeInChunks);
    public int BiomeVoronoiSearchRadius => Mathf.Max(1, _biomeVoronoiSearchRadius);
    public int BuildingEnergyCountMin => _buildingEnergyCountMin;
    public int BuildingEnergyCountMax => _buildingEnergyCountMax;
    public int GoalCount => _goalCount;
    public int RegionEnergyTransportCostMinCents => Mathf.Max(0, _regionEnergyTransportCostMinCents);
    public int RegionEnergyTransportCostMaxCents => Mathf.Max(RegionEnergyTransportCostMinCents, _regionEnergyTransportCostMaxCents);
    public float TerrainHeightAmplitude => Mathf.Max(0f, _terrainHeightAmplitude);
    public float TerrainHeightOffset => _terrainHeightOffset;
    public float TerrainNoiseScale => Mathf.Max(0.001f, _terrainNoiseScale);
    public int TerrainNoiseOctaves => Mathf.Max(1, _terrainNoiseOctaves);
    public float TerrainNoisePersistence => Mathf.Clamp01(_terrainNoisePersistence);
    public float TerrainNoiseLacunarity => Mathf.Max(1f, _terrainNoiseLacunarity);
    public float TerrainSkirtDepth => Mathf.Max(0f, _terrainSkirtDepth);
    public EnergyVector FurnaceEnergyCostPerSpiritMin => _furnaceEnergyCostPerSpiritMin;
    public EnergyVector FurnaceEnergyCostPerSpiritMax => _furnaceEnergyCostPerSpiritMax;
    public EnergyVector CageEnergyCostPerSpiritSecondMin => _cageEnergyCostPerSpiritSecondMin;
    public EnergyVector CageEnergyCostPerSpiritSecondMax => _cageEnergyCostPerSpiritSecondMax;
    public CMS Content => _cms;

    public int GetTerrainLodResolution(int chunkDistance)
    {
        if (_terrainLodResolutions == null || _terrainLodResolutions.Length == 0)
            return 16;

        var index = Mathf.Clamp(chunkDistance, 0, _terrainLodResolutions.Length - 1);
        return Mathf.Max(1, _terrainLodResolutions[index]);
    }

    public MobLevelChance[] GetBuildingMobLevelChances(Zone zone)
    {
        if (_buildingMobLevelChances == null)
            return Array.Empty<MobLevelChance>();

        for (var i = 0; i < _buildingMobLevelChances.Length; i++)
        {
            var zoneChances = _buildingMobLevelChances[i];

            if (zoneChances != null && zoneChances.zone == zone)
                return zoneChances.chances ?? Array.Empty<MobLevelChance>();
        }

        return Array.Empty<MobLevelChance>();
    }
}

[Serializable]
public class ZoneMobLevelChances
{
    public Zone zone;
    public MobLevelChance[] chances;

    public ZoneMobLevelChances()
    {
    }

    public ZoneMobLevelChances(Zone zone, MobLevelChance[] chances)
    {
        this.zone = zone;
        this.chances = chances;
    }
}

[Serializable]
public struct MobLevelChance
{
    public MobLevel mobLevel;
    public int chance;

    public MobLevelChance(MobLevel mobLevel, int chance)
    {
        this.mobLevel = mobLevel;
        this.chance = chance;
    }
}
