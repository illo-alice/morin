using System.Collections.Generic;
using UnityEngine;

public static class BuildingUtil
{
    public static BuildingData GetBuildingByStableId(int stableId)
    {
        return TryGetBuildingByStableId(stableId, out var buildingData) ? buildingData : null;
    }

    public static bool TryGetBuildingByStableId(int stableId, out BuildingData buildingData)
    {
        buildingData = null;

        var dimension = WorldParameters.WorldDimension;

        for (var x = 0; x < dimension; x++)
        for (var y = 0; y < dimension; y++)
        {
            if (TryGetBuildingByStableId(x, y, stableId, out buildingData))
                return true;
        }

        return false;
    }

    public static BuildingData GetBuildingByStableId(Vector2Int chunkId, int stableId)
    {
        return TryGetBuildingByStableId(chunkId, stableId, out var buildingData) ? buildingData : null;
    }

    public static bool TryGetBuildingByStableId(Vector2Int chunkId, int stableId, out BuildingData buildingData)
    {
        return TryGetBuildingByStableId(chunkId.x, chunkId.y, stableId, out buildingData);
    }

    public static BuildingData GetBuildingByStableId(int chunkX, int chunkY, int stableId)
    {
        return TryGetBuildingByStableId(chunkX, chunkY, stableId, out var buildingData) ? buildingData : null;
    }

    public static bool TryGetBuildingByStableId(int chunkX, int chunkY, int stableId, out BuildingData buildingData)
    {
        return TryGetBuildingByStableId(chunkX, chunkY, ChunkUtil.GetPropsByChunkId(chunkX, chunkY), stableId, out buildingData);
    }

    public static bool TryGetBuildingByStableId(
        int chunkX,
        int chunkY,
        ProceduralSpawnInstance[] props,
        int stableId,
        out BuildingData buildingData)
    {
        buildingData = null;

        if (props == null)
            return false;

        var buildingPropIndex = 0;

        for (var i = 0; i < props.Length; i++)
        {
            var prop = props[i];

            if (!prop.IsBuilding)
                continue;

            if (prop.stableId == stableId)
            {
                buildingData = CreateBuildingData(chunkX, chunkY, buildingPropIndex, prop);
                return true;
            }

            buildingPropIndex++;
        }

        return false;
    }

    public static List<BuildingData> GetBuildingsByChunkId(Vector2Int chunkId)
    {
        return GetBuildingsByChunkId(chunkId.x, chunkId.y);
    }

    public static List<BuildingData> GetBuildingsByChunkId(Vector2Int chunkId, ProceduralSpawnInstance[] props)
    {
        return GetBuildingsByChunkId(chunkId.x, chunkId.y, props);
    }

    public static List<BuildingData> GetBuildingsByChunkId(int x, int y)
    {
        return GetBuildingsByChunkId(x, y, ChunkUtil.GetPropsByChunkId(x, y));
    }

    public static List<BuildingData> GetBuildingsByChunkId(int x, int y, ProceduralSpawnInstance[] props)
    {
        var result = new List<BuildingData>();

        if (props == null)
            return result;

        var buildingPropIndex = 0;

        for (var i = 0; i < props.Length; i++)
        {
            var prop = props[i];

            if (!prop.IsBuilding)
                continue;

            result.Add(CreateBuildingData(x, y, buildingPropIndex, prop));
            buildingPropIndex++;
        }

        return result;
    }

    public static BuildingData CreateBuildingData(int chunkX, int chunkY, int propIndex, ProceduralSpawnInstance prop)
    {
        var biomeRegionId = BiomeUtil.GetRegionIdByPoint(prop.position);
        var zone = ZoneUtil.GetZoneByPoint(prop.position);

        return new BuildingData
        {
            content = prop.Content,
            type = prop.StructureType,
            contentId = prop.ContentId,
            typeId = prop.TypeId,
            displayName = GetDisplayName(prop.Content, prop.ContentId),
            minimapIcon = GetMinimapIcon(prop.Content),
            stableId = prop.stableId,
            biomeType = prop.BiomeType,
            mobType = MobTypeEnum.FromBiomeType(prop.BiomeType),
            baseEnergyType = EnergyTypeEnum.FromBiomeType(prop.BiomeType),
            spiritType = RandomUtil.GetSpiritType(chunkX, chunkY, propIndex, prop, biomeRegionId),
            energyCount = GetEnergyCount(chunkX, chunkY, propIndex, prop, biomeRegionId, zone),
            mobLevel = GetMobLevel(chunkX, chunkY, propIndex, prop, biomeRegionId, zone),
            biomeRegionId = biomeRegionId,
            position = prop.position,
        };
    }

    private static string GetDisplayName(CMSContent content, string fallback)
    {
        if (content != null &&
            content.TryGet<IContentDisplayFeature>(out var display) &&
            !string.IsNullOrWhiteSpace(display.DisplayName))
            return display.DisplayName;

        return string.IsNullOrWhiteSpace(fallback) ? "Building" : fallback;
    }

    private static Sprite GetMinimapIcon(CMSContent content)
    {
        return content != null &&
               content.TryGet<IMinimapIconFeature>(out var icon)
            ? icon.MinimapIcon
            : null;
    }

    public static int GetEnergyCount(int chunkX, int chunkY, int propIndex, ProceduralSpawnInstance prop, int biomeRegionId, Zone zone)
    {
        var min = Mathf.Min(WorldParameters.BuildingEnergyCountMin, WorldParameters.BuildingEnergyCountMax);
        var max = Mathf.Max(WorldParameters.BuildingEnergyCountMin, WorldParameters.BuildingEnergyCountMax);
        var totalCount = max - min + 1;
        var zoneIndex = GetZoneDangerIndex(zone);
        var zoneCount = Mathf.Max(1, ZoneEnum.Count);
        var zoneMin = min + Mathf.FloorToInt(totalCount * (zoneIndex / (float)zoneCount));
        var zoneMaxExclusive = min + Mathf.CeilToInt(totalCount * ((zoneIndex + 1) / (float)zoneCount));

        zoneMin = Mathf.Clamp(zoneMin, min, max);
        zoneMaxExclusive = Mathf.Clamp(zoneMaxExclusive, zoneMin + 1, max + 1);

        return RandomUtil.Range(
            zoneMin,
            zoneMaxExclusive,
            WorldParameters.Seed,
            chunkX,
            chunkY,
            propIndex,
            (int)(prop.position.x * 1000f),
            (int)(prop.position.y * 1000f),
            biomeRegionId,
            (int)prop.BiomeType,
            (int)zone
        );
    }

    private static int GetZoneDangerIndex(Zone zone)
    {
        switch (zone)
        {
            case Zone.Easy:
                return 0;
            case Zone.Normal:
                return 1;
            case Zone.Hard:
                return 2;
            default:
                return 0;
        }
    }

    public static MobLevel GetMobLevel(int chunkX, int chunkY, int propIndex, ProceduralSpawnInstance prop, int biomeRegionId, Zone zone)
    {
        var chances = WorldParameters.GetBuildingMobLevelChances(zone);

        if (chances == null || chances.Length == 0)
            return MobLevel.Normal;

        var totalChance = 0;

        for (var i = 0; i < chances.Length; i++)
            totalChance += Mathf.Max(0, chances[i].chance);

        if (totalChance <= 0)
            return MobLevel.Normal;

        var roll = RandomUtil.Range(
            0,
            totalChance,
            WorldParameters.Seed,
            chunkX,
            chunkY,
            propIndex,
            (int)(prop.position.x * 1000f),
            (int)(prop.position.y * 1000f),
            biomeRegionId,
            (int)prop.BiomeType,
            (int)zone,
            1
        );

        var currentChance = 0;

        for (var i = 0; i < chances.Length; i++)
        {
            currentChance += Mathf.Max(0, chances[i].chance);

            if (roll < currentChance)
                return chances[i].mobLevel;
        }

        return chances[chances.Length - 1].mobLevel;
    }
}
