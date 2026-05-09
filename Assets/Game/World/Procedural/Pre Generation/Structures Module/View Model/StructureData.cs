using UnityEngine;

public class StructureData : IStructureDescriptor
{
    public int stableId;
    public string contentId;
    public CMSContent content;
    public StructureTypeFeature type;
    public string typeId;
    public int spawnPriority;
    public BiomeType biomeType;
    public int biomeRegionId;
    public Vector2 position;

    public int StableId => stableId;
    public string ContentId => contentId;
    public string DisplayName => TryGetDisplayName(content, out var displayName) ? displayName : TypeId;
    public StructureTypeFeature Type => type;
    public string TypeId => string.IsNullOrWhiteSpace(typeId) ? type != null ? type.TypeId : StructureTypeIds.Environment : typeId;
    public Sprite MinimapIcon
    {
        get
        {
            return GetMinimapIcon(content);
        }
    }
    public BiomeType BiomeType => biomeType;
    public int RegionId => biomeRegionId;
    public Vector2 Position => position;

    private static bool TryGetDisplayName(CMSContent content, out string displayName)
    {
        displayName = null;

        if (content == null ||
            !content.TryGet<IContentDisplayFeature>(out var display) ||
            string.IsNullOrWhiteSpace(display.DisplayName))
        {
            return false;
        }

        displayName = display.DisplayName;
        return true;
    }

    private static Sprite GetMinimapIcon(CMSContent content)
    {
        return content != null &&
               content.TryGet<IMinimapIconFeature>(out var icon)
            ? icon.MinimapIcon
            : null;
    }
}
