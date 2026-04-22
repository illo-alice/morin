public class PlayerPrefs
{
    public static int ViewDistance { get; set; } = 10;
    public static int[] TerrainLodResolutions { get; set; } = { 32, 16, 8 };

    public static int GetTerrainLodResolution(int chunkDistance)
    {
        var levels = TerrainLodResolutions;

        if (levels == null || levels.Length == 0)
            return 16;

        var index = UnityEngine.Mathf.Clamp(chunkDistance, 0, levels.Length - 1);
        return UnityEngine.Mathf.Max(1, levels[index]);
    }
}
