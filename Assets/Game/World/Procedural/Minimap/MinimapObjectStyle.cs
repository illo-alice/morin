using UnityEngine;

public static class MinimapObjectStyle
{
    public static Color32 GetTextureColor(MinimapObjectInfo info)
    {
        if (info == null)
            return new Color32(255, 255, 255, 255);

        if (info.Type != null)
            return info.Type.MapColor;

        return new Color32(255, 255, 255, 255);
    }

    public static Color GetDebugColor(IStructureDescriptor descriptor)
    {
        if (descriptor == null)
            return Color.white;

        if (descriptor.Type != null)
            return descriptor.Type.MapColor;

        return Color.white;
    }
}
