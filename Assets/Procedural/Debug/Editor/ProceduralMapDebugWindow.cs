using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ProceduralMapDebugWindow : EditorWindow
{
    private const int PreviewSize = 512;

    private static readonly Color BuildingColor = new(1f, 0.08f, 0.08f, 1f);
    private static readonly Color FurnaceColor = new(1f, 0.55f, 0.05f, 1f);
    private static readonly Color CageColor = new(0.1f, 0.85f, 1f, 1f);
    private static readonly Color FunnelColor = new(0.1f, 1f, 0.35f, 1f);
    private static readonly Color BoundaryColor = new(0.02f, 0.02f, 0.025f, 1f);

    [SerializeField] private bool _drawRegions;

    private Texture2D _texture;
    private Vector2 _scroll;
    private int _buildingCount;
    private int _structureCount;
    private int _regionCount;

    [MenuItem("Morin/Procedural/Map Debug")]
    public static void Open()
    {
        GetWindow<ProceduralMapDebugWindow>("Map Debug");
    }

    private void OnEnable()
    {
        Generate();
    }

    private void OnGUI()
    {
        EditorGUI.BeginChangeCheck();

        _drawRegions = EditorGUILayout.Toggle("Draw Regions", _drawRegions);

        if (EditorGUI.EndChangeCheck())
            Generate();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Refresh From PreGenerator", GUILayout.Height(28)))
                Generate();

            if (GUILayout.Button("Clear", GUILayout.Height(28)))
                Clear();
        }

        EditorGUILayout.LabelField($"Buildings: {_buildingCount}");
        EditorGUILayout.LabelField($"Structures: {_structureCount}");
        EditorGUILayout.LabelField($"Regions: {_regionCount}");
        EditorGUILayout.LabelField("Legend: Buildings red, Furnace orange, Cage cyan, Funnel green.");

        if (_texture == null)
        {
            EditorGUILayout.HelpBox(
                "No pre-generated data found. Enter Play Mode and wait until PreGeneratorBoot.currentData is ready, then press Refresh.",
                MessageType.Info
            );
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        var rect = GUILayoutUtility.GetRect(_texture.width, _texture.height, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
        EditorGUI.DrawPreviewTexture(rect, _texture, null, ScaleMode.ScaleToFit);
        EditorGUILayout.EndScrollView();
    }

    private void Generate()
    {
        var preGenerator = FindFirstObjectByType<PreGeneratorBoot>();

        if (preGenerator == null || preGenerator.currentData == null)
        {
            Clear();
            return;
        }

        var worldSize = WorldParameters.WorldSize;
        var textureSize = Mathf.Min(PreviewSize, Mathf.Max(128, worldSize));
        _texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };

        DrawBackground(textureSize, worldSize);
        DrawChunkGrid(textureSize);

        var buildings = preGenerator.currentData.buildings ?? new List<BuildingData>();
        var structures = preGenerator.currentData.structures ?? new List<StructureData>();

        _buildingCount = buildings.Count;
        _structureCount = structures.Count;

        DrawBuildings(buildings, textureSize, worldSize);
        DrawStructures(structures, textureSize, worldSize);

        _texture.Apply();
        Repaint();
    }

    private void Clear()
    {
        _texture = null;
        _buildingCount = 0;
        _structureCount = 0;
        _regionCount = 0;
        Repaint();
    }

    private void DrawBackground(int textureSize, int worldSize)
    {
        var regionIds = _drawRegions ? BuildRegionIdMap(textureSize, worldSize) : null;
        _regionCount = _drawRegions ? CountRegions(regionIds, textureSize) : CountGeneratedRegions();

        for (var x = 0; x < textureSize; x++)
        for (var y = 0; y < textureSize; y++)
        {
            var worldPoint = TextureToWorldPoint(x, y, textureSize, worldSize);
            var color = _drawRegions
                ? GetRegionColor(regionIds[x, y])
                : GetBiomeColor(BiomeUtil.GetBiomeByPoint(worldPoint));

            if (_drawRegions && IsRegionBoundary(regionIds, x, y, textureSize))
                color = BoundaryColor;

            _texture.SetPixel(x, y, color);
        }
    }

    private int[,] BuildRegionIdMap(int textureSize, int worldSize)
    {
        var regionIds = new int[textureSize, textureSize];

        for (var x = 0; x < textureSize; x++)
        for (var y = 0; y < textureSize; y++)
            regionIds[x, y] = BiomeUtil.GetRegionIdByPoint(TextureToWorldPoint(x, y, textureSize, worldSize));

        return regionIds;
    }

    private int CountRegions(int[,] regionIds, int textureSize)
    {
        var ids = new HashSet<int>();

        for (var x = 0; x < textureSize; x++)
        for (var y = 0; y < textureSize; y++)
            ids.Add(regionIds[x, y]);

        return ids.Count;
    }

    private int CountGeneratedRegions()
    {
        var sampleStep = Mathf.Max(1, WorldParameters.ChunkSize / 4);
        return BiomeUtil.GetBiomeRegions(sampleStep).Count;
    }

    private void DrawChunkGrid(int textureSize)
    {
        var dimension = WorldParameters.WorldDimension;
        var chunkSizeInPixels = textureSize / (float)dimension;
        var gridColor = new Color(0f, 0f, 0f, 0.35f);

        for (var i = 0; i <= dimension; i++)
        {
            var pixel = Mathf.RoundToInt(i * chunkSizeInPixels);
            DrawLine(pixel, 0, pixel, textureSize - 1, gridColor);
            DrawLine(0, pixel, textureSize - 1, pixel, gridColor);
        }
    }

    private void DrawBuildings(List<BuildingData> buildings, int textureSize, int worldSize)
    {
        for (var i = 0; i < buildings.Count; i++)
            DrawPoint(WorldToTexturePoint(buildings[i].position, textureSize, worldSize), BuildingColor, 3);
    }

    private void DrawStructures(List<StructureData> structures, int textureSize, int worldSize)
    {
        for (var i = 0; i < structures.Count; i++)
        {
            var color = GetStructureColor(structures[i].propType);
            DrawPoint(WorldToTexturePoint(structures[i].position, textureSize, worldSize), color, 3);
        }
    }

    private bool IsRegionBoundary(int[,] regionIds, int x, int y, int textureSize)
    {
        var regionId = regionIds[x, y];

        return x > 0 && regionIds[x - 1, y] != regionId ||
               y > 0 && regionIds[x, y - 1] != regionId ||
               x + 1 < textureSize && regionIds[x + 1, y] != regionId ||
               y + 1 < textureSize && regionIds[x, y + 1] != regionId;
    }

    private Vector2 TextureToWorldPoint(int x, int y, int textureSize, int worldSize)
    {
        return new Vector2(
            x / (float)(textureSize - 1) * worldSize,
            y / (float)(textureSize - 1) * worldSize
        );
    }

    private Vector2Int WorldToTexturePoint(Vector2 point, int textureSize, int worldSize)
    {
        return new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(point.x / worldSize * (textureSize - 1)), 0, textureSize - 1),
            Mathf.Clamp(Mathf.RoundToInt(point.y / worldSize * (textureSize - 1)), 0, textureSize - 1)
        );
    }

    private void DrawPoint(Vector2Int center, Color color, int radius)
    {
        for (var x = -radius; x <= radius; x++)
        for (var y = -radius; y <= radius; y++)
        {
            if (x * x + y * y > radius * radius)
                continue;

            var px = center.x + x;
            var py = center.y + y;

            if (px < 0 || py < 0 || px >= _texture.width || py >= _texture.height)
                continue;

            _texture.SetPixel(px, py, color);
        }
    }

    private void DrawLine(int x0, int y0, int x1, int y1, Color color)
    {
        if (_texture == null)
            return;

        var dx = Mathf.Abs(x1 - x0);
        var dy = -Mathf.Abs(y1 - y0);
        var sx = x0 < x1 ? 1 : -1;
        var sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;

        while (true)
        {
            if (x0 >= 0 && y0 >= 0 && x0 < _texture.width && y0 < _texture.height)
                _texture.SetPixel(x0, y0, color);

            if (x0 == x1 && y0 == y1)
                break;

            var e2 = 2 * error;

            if (e2 >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (e2 <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    private static Color GetBiomeColor(BiomeType biomeType)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                return new Color(0.42f, 0.22f, 0.68f, 1f);
            case BiomeType.Yellow:
                return new Color(0.92f, 0.78f, 0.24f, 1f);
            case BiomeType.Red:
                return new Color(0.78f, 0.18f, 0.14f, 1f);
            default:
                return Color.gray;
        }
    }

    private static Color GetRegionColor(int regionId)
    {
        var r = RandomUtil.Value01(regionId, 1);
        var g = RandomUtil.Value01(regionId, 2);
        var b = RandomUtil.Value01(regionId, 3);

        return Color.Lerp(new Color(r, g, b, 1f), Color.white, 0.18f);
    }

    private static Color GetStructureColor(PropType propType)
    {
        switch (propType)
        {
            case PropType.Furnace:
                return FurnaceColor;
            case PropType.Cage:
                return CageColor;
            case PropType.Funnel:
                return FunnelColor;
            default:
                return Color.white;
        }
    }
}
