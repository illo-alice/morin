using System;
using System.Collections.Generic;
using UnityEngine;

public enum MinimapObjectKind
{
    Building,
    Structure,
}

public sealed class MinimapObjectInfo : IStructureDescriptor
{
    public int StableId { get; }
    public MinimapObjectKind Kind { get; }
    public string ContentId { get; }
    public CMSContent Content { get; }
    public string DisplayName { get; }
    public StructureTypeFeature Type { get; }
    public string TypeId { get; }
    public Sprite MinimapIcon { get; }
    public BiomeType BiomeType { get; }
    public int RegionId { get; }
    public Vector2 Position { get; }
    public IReadOnlyList<string> GoalNames { get; }

    public MinimapObjectInfo(
        int stableId,
        MinimapObjectKind kind,
        CMSContent content,
        string contentId,
        string displayName,
        StructureTypeFeature type,
        string typeId,
        Sprite icon,
        BiomeType biomeType,
        int regionId,
        Vector2 position,
        IReadOnlyList<string> goalNames)
    {
        StableId = stableId;
        Kind = kind;
        Content = content;
        ContentId = contentId;
        Type = type;
        TypeId = string.IsNullOrWhiteSpace(typeId) ? type != null ? type.TypeId : StructureTypeIds.Environment : typeId;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? TypeId : displayName;
        MinimapIcon = icon;
        BiomeType = biomeType;
        RegionId = regionId;
        Position = position;
        GoalNames = goalNames ?? Array.Empty<string>();
    }
}
