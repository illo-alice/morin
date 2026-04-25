using System.Collections.Generic;
using UnityEngine;

public static class BuildingUtil
{
    public static List<BuildingData> GetBuildingsByChunkId(Vector2Int chunkId)
    {
        return GetBuildingsByChunkId(chunkId.x, chunkId.y);
    }

    public static List<BuildingData> GetBuildingsByChunkId(int x, int y)
    {
        var props = ChunkUtil.GetPropsByChunkId(x, y, PropType.Building);
        var result = new List<BuildingData>(props.Length);

        for (var propIndex = 0; propIndex < props.Length; propIndex++)
            result.Add(CreateBuildingData(x, y, propIndex, props[propIndex]));

        return result;
    }

    public static BuildingData CreateBuildingData(int chunkX, int chunkY, int propIndex, PropData prop)
    {
        var biomeRegionId = BiomeUtil.GetRegionIdByPoint(prop.position);
        var zone = ZoneUtil.GetZoneByPoint(prop.position);

        return new BuildingData
        {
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

    public static int GetEnergyCount(int chunkX, int chunkY, int propIndex, PropData prop, int biomeRegionId, Zone zone)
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

    public static MobLevel GetMobLevel(int chunkX, int chunkY, int propIndex, PropData prop, int biomeRegionId, Zone zone)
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
