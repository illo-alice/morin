using System.Collections.Generic;
using UnityEngine;

public static class MinimapObjectFactory
{
    public static MinimapObjectInfo FromBuilding(BuildingData building, IReadOnlyList<string> goalNames)
    {
        return new MinimapObjectInfo(
            building.stableId,
            MinimapObjectKind.Building,
            building.content,
            building.contentId,
            building.displayName,
            building.type,
            building.typeId,
            building.minimapIcon,
            building.biomeType,
            building.biomeRegionId,
            building.position,
            goalNames
        );
    }

    public static MinimapObjectInfo FromStructure(StructureData structure, IReadOnlyList<string> goalNames)
    {
        return new MinimapObjectInfo(
            structure.StableId,
            MinimapObjectKind.Structure,
            structure.content,
            structure.ContentId,
            structure.DisplayName,
            structure.Type,
            structure.TypeId,
            structure.MinimapIcon,
            structure.BiomeType,
            structure.RegionId,
            structure.Position,
            goalNames
        );
    }
}
