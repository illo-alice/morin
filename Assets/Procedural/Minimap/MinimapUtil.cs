using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class MinimapUtil
{
    private static readonly Color32 PurpleBiomeColor = new(107, 56, 173, 255);
    private static readonly Color32 YellowBiomeColor = new(235, 199, 61, 255);
    private static readonly Color32 RedBiomeColor = new(199, 46, 36, 255);
    private static readonly Color32 BoundaryColor = new(5, 5, 6, 255);
    private static readonly Color32 GridColor = new(0, 0, 0, 90);
    private static readonly Color32 BuildingColor = new(255, 20, 20, 255);
    private static readonly Color32 FurnaceColor = new(255, 140, 13, 255);
    private static readonly Color32 CageColor = new(26, 217, 255, 255);
    private static readonly Color32 FunnelColor = new(26, 255, 89, 255);
    private static readonly Color32 EnergyManipulatorColor = new(189, 84, 255, 255);

    public static MinimapTextureResult CreateTexture(PreGeneratorData data, MinimapTextureOptions options)
    {
        var textureSize = Mathf.Max(16, options.textureSize);
        var worldSize = WorldParameters.WorldSize;
        var pixels = new Color32[textureSize * textureSize];
        var regionIds = new int[textureSize * textureSize];

        FillBackground(pixels, regionIds, textureSize, worldSize, data, options.drawRegions, options.drawBorders);

        if (options.drawChunkGrid)
            DrawChunkGrid(pixels, textureSize);

        if (options.drawObjects)
            DrawObjects(pixels, textureSize, worldSize, data);

        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            filterMode = options.filterMode,
            wrapMode = TextureWrapMode.Clamp,
        };

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return new MinimapTextureResult(texture, regionIds, textureSize);
    }

    private static Texture2D CreateTextureFromPixels(Color32[] pixels, int textureSize, FilterMode filterMode)
    {
        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            filterMode = filterMode,
            wrapMode = TextureWrapMode.Clamp,
        };

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    public static IEnumerator CreateTextureRoutine(
        PreGeneratorData data,
        MinimapTextureOptions options,
        Action<MinimapTextureResult> onComplete,
        Action<MinimapGenerationProgress> onProgress = null)
    {
        var textureSize = Mathf.Max(16, options.textureSize);
        var worldSize = WorldParameters.WorldSize;
        var rowsPerFrame = Mathf.Max(1, options.rowsPerFrame);
        var pixels = new Color32[textureSize * textureSize];
        var regionIds = new int[textureSize * textureSize];

        yield return FillBackgroundRoutine(
            pixels,
            regionIds,
            textureSize,
            worldSize,
            data,
            options.drawRegions,
            rowsPerFrame,
            progress => onProgress?.Invoke(new MinimapGenerationProgress(progress * 0.75f, "Generating minimap background"))
        );

        if (options.drawBorders)
        {
            yield return DrawRegionBoundariesRoutine(
                pixels,
                regionIds,
                textureSize,
                rowsPerFrame,
                progress => onProgress?.Invoke(new MinimapGenerationProgress(0.75f + progress * 0.15f, "Generating minimap borders"))
            );
        }

        if (options.drawChunkGrid)
            DrawChunkGrid(pixels, textureSize);

        if (options.drawObjects)
            DrawObjects(pixels, textureSize, worldSize, data);

        onProgress?.Invoke(new MinimapGenerationProgress(0.95f, "Applying minimap texture"));
        yield return null;

        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            filterMode = options.filterMode,
            wrapMode = TextureWrapMode.Clamp,
        };

        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        onProgress?.Invoke(new MinimapGenerationProgress(1f, "Minimap generated"));
        onComplete?.Invoke(new MinimapTextureResult(texture, regionIds, textureSize));
    }

    public static IEnumerator CreateTextureSetRoutine(
        PreGeneratorData data,
        MinimapTextureSetOptions options,
        Action<MinimapTextureSetResult> onComplete,
        Action<MinimapGenerationProgress> onProgress = null)
    {
        var textureSize = Mathf.Max(16, options.textureSize);
        var worldSize = WorldParameters.WorldSize;
        var rowsPerFrame = Mathf.Max(1, options.rowsPerFrame);
        var regionIds = new int[textureSize * textureSize];
        var biomeTypes = new BiomeType[textureSize * textureSize];
        var regionPixels = new Color32[textureSize * textureSize];
        var biomePixels = new Color32[textureSize * textureSize];

        yield return SampleMapRoutine(
            regionIds,
            biomeTypes,
            textureSize,
            worldSize,
            rowsPerFrame,
            progress => onProgress?.Invoke(new MinimapGenerationProgress(progress * 0.62f, "Sampling minimap"))
        );

        yield return BuildRegionPixelsRoutine(
            regionPixels,
            regionIds,
            textureSize,
            rowsPerFrame,
            progress => onProgress?.Invoke(new MinimapGenerationProgress(0.62f + progress * 0.12f, "Building region minimap"))
        );

        yield return BuildBiomePixelsRoutine(
            biomePixels,
            biomeTypes,
            textureSize,
            rowsPerFrame,
            progress => onProgress?.Invoke(new MinimapGenerationProgress(0.74f + progress * 0.12f, "Building biome minimap"))
        );

        if (options.drawRegionBorders)
        {
            yield return DrawRegionBoundariesRoutine(
                regionPixels,
                regionIds,
                textureSize,
                rowsPerFrame,
                progress => onProgress?.Invoke(new MinimapGenerationProgress(0.86f + progress * 0.04f, "Building region borders"))
            );
        }

        if (options.drawBiomeRegionBorders)
        {
            yield return DrawRegionBoundariesRoutine(
                biomePixels,
                regionIds,
                textureSize,
                rowsPerFrame,
                progress => onProgress?.Invoke(new MinimapGenerationProgress(0.9f + progress * 0.04f, "Building biome borders"))
            );
        }

        if (options.drawChunkGrid)
        {
            DrawChunkGrid(regionPixels, textureSize);
            DrawChunkGrid(biomePixels, textureSize);
        }

        if (options.drawObjects)
        {
            DrawObjects(regionPixels, textureSize, worldSize, data);
            DrawObjects(biomePixels, textureSize, worldSize, data);
        }

        onProgress?.Invoke(new MinimapGenerationProgress(0.96f, "Applying minimap textures"));
        yield return null;

        var regionTexture = CreateTextureFromPixels(regionPixels, textureSize, options.filterMode);
        var biomeTexture = CreateTextureFromPixels(biomePixels, textureSize, options.filterMode);

        onProgress?.Invoke(new MinimapGenerationProgress(1f, "Minimap generated"));
        onComplete?.Invoke(new MinimapTextureSetResult(regionTexture, biomeTexture, regionIds, textureSize));
    }

    private static IEnumerator SampleMapRoutine(
        int[] regionIds,
        BiomeType[] biomeTypes,
        int textureSize,
        int worldSize,
        int rowsPerFrame,
        Action<float> onProgress)
    {
        for (var y = 0; y < textureSize; y++)
        {
            for (var x = 0; x < textureSize; x++)
            {
                var worldPoint = TextureToWorldPoint(x, y, textureSize, worldSize);
                var pixelIndex = GetPixelIndex(x, y, textureSize);
                regionIds[pixelIndex] = BiomeUtil.GetRegionIdByPoint(worldPoint);
                biomeTypes[pixelIndex] = BiomeUtil.GetBiomeByPoint(worldPoint);
            }

            if ((y + 1) % rowsPerFrame != 0 && y + 1 < textureSize)
                continue;

            onProgress?.Invoke((y + 1) / (float)textureSize);
            yield return null;
        }
    }

    private static IEnumerator BuildRegionPixelsRoutine(
        Color32[] pixels,
        int[] regionIds,
        int textureSize,
        int rowsPerFrame,
        Action<float> onProgress)
    {
        for (var y = 0; y < textureSize; y++)
        {
            for (var x = 0; x < textureSize; x++)
            {
                var pixelIndex = GetPixelIndex(x, y, textureSize);
                pixels[pixelIndex] = GetRegionColor(regionIds[pixelIndex]);
            }

            if ((y + 1) % rowsPerFrame != 0 && y + 1 < textureSize)
                continue;

            onProgress?.Invoke((y + 1) / (float)textureSize);
            yield return null;
        }
    }

    private static IEnumerator BuildBiomePixelsRoutine(
        Color32[] pixels,
        BiomeType[] biomeTypes,
        int textureSize,
        int rowsPerFrame,
        Action<float> onProgress)
    {
        for (var y = 0; y < textureSize; y++)
        {
            for (var x = 0; x < textureSize; x++)
            {
                var pixelIndex = GetPixelIndex(x, y, textureSize);
                pixels[pixelIndex] = GetBiomeColor(biomeTypes[pixelIndex]);
            }

            if ((y + 1) % rowsPerFrame != 0 && y + 1 < textureSize)
                continue;

            onProgress?.Invoke((y + 1) / (float)textureSize);
            yield return null;
        }
    }

    private static void FillBackground(
        Color32[] pixels,
        int[] regionIds,
        int textureSize,
        int worldSize,
        PreGeneratorData data,
        bool drawRegions,
        bool drawBorders)
    {
        for (var y = 0; y < textureSize; y++)
        for (var x = 0; x < textureSize; x++)
        {
            var worldPoint = TextureToWorldPoint(x, y, textureSize, worldSize);
            var pixelIndex = GetPixelIndex(x, y, textureSize);
            var regionId = BiomeUtil.GetRegionIdByPoint(worldPoint);
            regionIds[pixelIndex] = regionId;

            if (drawRegions)
            {
                pixels[pixelIndex] = GetRegionColor(regionId);
                continue;
            }

            pixels[pixelIndex] = GetBiomeColor(BiomeUtil.GetBiomeByPoint(worldPoint));
        }

        if (drawBorders)
            DrawRegionBoundaries(pixels, regionIds, textureSize);
    }

    private static IEnumerator FillBackgroundRoutine(
        Color32[] pixels,
        int[] regionIds,
        int textureSize,
        int worldSize,
        PreGeneratorData data,
        bool drawRegions,
        int rowsPerFrame,
        Action<float> onProgress)
    {
        for (var y = 0; y < textureSize; y++)
        {
            for (var x = 0; x < textureSize; x++)
            {
                var worldPoint = TextureToWorldPoint(x, y, textureSize, worldSize);
                var pixelIndex = GetPixelIndex(x, y, textureSize);
                var regionId = BiomeUtil.GetRegionIdByPoint(worldPoint);
                regionIds[pixelIndex] = regionId;

                if (drawRegions)
                {
                    pixels[pixelIndex] = GetRegionColor(regionId);
                    continue;
                }

                pixels[pixelIndex] = GetBiomeColor(BiomeUtil.GetBiomeByPoint(worldPoint));
            }

            if ((y + 1) % rowsPerFrame != 0 && y + 1 < textureSize)
                continue;

            onProgress?.Invoke((y + 1) / (float)textureSize);
            yield return null;
        }
    }

    private static void DrawRegionBoundaries(Color32[] pixels, int[] regionIds, int textureSize)
    {
        for (var y = 0; y < textureSize; y++)
        for (var x = 0; x < textureSize; x++)
        {
            var index = GetPixelIndex(x, y, textureSize);
            var regionId = regionIds[index];

            if (x > 0 && regionIds[GetPixelIndex(x - 1, y, textureSize)] != regionId ||
                y > 0 && regionIds[GetPixelIndex(x, y - 1, textureSize)] != regionId ||
                x + 1 < textureSize && regionIds[GetPixelIndex(x + 1, y, textureSize)] != regionId ||
                y + 1 < textureSize && regionIds[GetPixelIndex(x, y + 1, textureSize)] != regionId)
                pixels[index] = BoundaryColor;
        }
    }

    private static IEnumerator DrawRegionBoundariesRoutine(
        Color32[] pixels,
        int[] regionIds,
        int textureSize,
        int rowsPerFrame,
        Action<float> onProgress)
    {
        for (var y = 0; y < textureSize; y++)
        {
            for (var x = 0; x < textureSize; x++)
            {
                var index = GetPixelIndex(x, y, textureSize);
                var regionId = regionIds[index];

                if (x > 0 && regionIds[GetPixelIndex(x - 1, y, textureSize)] != regionId ||
                    y > 0 && regionIds[GetPixelIndex(x, y - 1, textureSize)] != regionId ||
                    x + 1 < textureSize && regionIds[GetPixelIndex(x + 1, y, textureSize)] != regionId ||
                    y + 1 < textureSize && regionIds[GetPixelIndex(x, y + 1, textureSize)] != regionId)
                    pixels[index] = BoundaryColor;
            }

            if ((y + 1) % rowsPerFrame != 0 && y + 1 < textureSize)
                continue;

            onProgress?.Invoke((y + 1) / (float)textureSize);
            yield return null;
        }
    }

    private static void DrawChunkGrid(Color32[] pixels, int textureSize)
    {
        var dimension = WorldParameters.WorldDimension;
        var chunkSizeInPixels = textureSize / (float)dimension;

        for (var i = 0; i <= dimension; i++)
        {
            var pixel = Mathf.RoundToInt(i * chunkSizeInPixels);
            DrawLine(pixels, textureSize, pixel, 0, pixel, textureSize - 1, GridColor);
            DrawLine(pixels, textureSize, 0, pixel, textureSize - 1, pixel, GridColor);
        }
    }

    private static void DrawObjects(Color32[] pixels, int textureSize, int worldSize, PreGeneratorData data)
    {
        var buildings = data?.Get<List<BuildingData>>();
        var structures = data?.Get<List<StructureData>>();

        if (buildings != null)
        {
            for (var i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] == null)
                    continue;

                DrawPoint(pixels, textureSize, WorldToTexturePoint(buildings[i].position, textureSize, worldSize), BuildingColor, 3);
            }
        }

        if (structures == null)
            return;

        for (var i = 0; i < structures.Count; i++)
        {
            if (structures[i] == null)
                continue;

            DrawPoint(
                pixels,
                textureSize,
                WorldToTexturePoint(structures[i].position, textureSize, worldSize),
                GetStructureColor(structures[i].propType),
                3
            );
        }
    }

    private static Vector2 TextureToWorldPoint(int x, int y, int textureSize, int worldSize)
    {
        return new Vector2(
            x / (float)(textureSize - 1) * worldSize,
            y / (float)(textureSize - 1) * worldSize
        );
    }

    public static Vector2Int WorldToTexturePoint(Vector2 point, int textureSize, int worldSize)
    {
        return new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(point.x / worldSize * (textureSize - 1)), 0, textureSize - 1),
            Mathf.Clamp(Mathf.RoundToInt(point.y / worldSize * (textureSize - 1)), 0, textureSize - 1)
        );
    }

    public static Texture2D CreateRegionHighlightTexture(
        IReadOnlyList<int> regionIdsByPixel,
        int textureSize,
        IEnumerable<int> regionIds,
        Color32 color)
    {
        var pixels = new Color32[textureSize * textureSize];

        if (regionIdsByPixel == null || regionIds == null)
            return CreateOverlayTexture(pixels, textureSize);

        var selectedRegionIds = new HashSet<int>(regionIds);

        if (selectedRegionIds.Count == 0)
            return CreateOverlayTexture(pixels, textureSize);

        for (var i = 0; i < pixels.Length && i < regionIdsByPixel.Count; i++)
        {
            if (selectedRegionIds.Contains(regionIdsByPixel[i]))
                pixels[i] = color;
        }

        return CreateOverlayTexture(pixels, textureSize);
    }

    public static Texture2D CreateRegionHighlightTexture(
        IReadOnlyList<int> regionIdsByPixel,
        int textureSize,
        int regionId,
        Color32 color)
    {
        return CreateRegionHighlightTexture(regionIdsByPixel, textureSize, Enumerable.Repeat(regionId, 1), color);
    }

    private static Texture2D CreateOverlayTexture(Color32[] pixels, int textureSize)
    {
        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    private static void DrawPoint(Color32[] pixels, int textureSize, Vector2Int center, Color32 color, int radius)
    {
        for (var x = -radius; x <= radius; x++)
        for (var y = -radius; y <= radius; y++)
        {
            if (x * x + y * y > radius * radius)
                continue;

            var px = center.x + x;
            var py = center.y + y;

            if (px < 0 || py < 0 || px >= textureSize || py >= textureSize)
                continue;

            pixels[GetPixelIndex(px, py, textureSize)] = color;
        }
    }

    private static void DrawLine(Color32[] pixels, int textureSize, int x0, int y0, int x1, int y1, Color32 color)
    {
        var dx = Mathf.Abs(x1 - x0);
        var dy = -Mathf.Abs(y1 - y0);
        var sx = x0 < x1 ? 1 : -1;
        var sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;

        while (true)
        {
            if (x0 >= 0 && y0 >= 0 && x0 < textureSize && y0 < textureSize)
                pixels[GetPixelIndex(x0, y0, textureSize)] = color;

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

    private static int GetPixelIndex(int x, int y, int textureSize)
    {
        return y * textureSize + x;
    }

    private static Color32 GetBiomeColor(BiomeType biomeType)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                return PurpleBiomeColor;
            case BiomeType.Yellow:
                return YellowBiomeColor;
            case BiomeType.Red:
                return RedBiomeColor;
            default:
                return new Color32(128, 128, 128, 255);
        }
    }

    private static Color32 GetRegionColor(int regionId)
    {
        var hue = RandomUtil.Value01(regionId, 1);
        var saturation = Mathf.Lerp(0.62f, 0.92f, RandomUtil.Value01(regionId, 2));
        var value = Mathf.Lerp(0.36f, 0.68f, RandomUtil.Value01(regionId, 3));
        var color = Color.HSVToRGB(hue, saturation, value);
        color.a = 1f;

        return color;
    }

    private static Color32 GetStructureColor(PropType propType)
    {
        switch (propType)
        {
            case PropType.Furnace:
                return FurnaceColor;
            case PropType.Cage:
                return CageColor;
            case PropType.Funnel:
                return FunnelColor;
            case PropType.EnergyManipulator:
                return EnergyManipulatorColor;
            default:
                return new Color32(255, 255, 255, 255);
        }
    }
}

public struct MinimapTextureOptions
{
    public int textureSize;
    public int rowsPerFrame;
    public bool drawRegions;
    public bool drawBorders;
    public bool drawObjects;
    public bool drawChunkGrid;
    public FilterMode filterMode;

    public static MinimapTextureOptions Default => new()
    {
        textureSize = 512,
        rowsPerFrame = 8,
        drawRegions = false,
        drawBorders = false,
        drawObjects = true,
        drawChunkGrid = true,
        filterMode = FilterMode.Point,
    };
}

public struct MinimapTextureSetOptions
{
    public int textureSize;
    public int rowsPerFrame;
    public bool drawRegionBorders;
    public bool drawBiomeRegionBorders;
    public bool drawObjects;
    public bool drawChunkGrid;
    public FilterMode filterMode;

    public static MinimapTextureSetOptions Default => new()
    {
        textureSize = 512,
        rowsPerFrame = 8,
        drawRegionBorders = false,
        drawBiomeRegionBorders = true,
        drawObjects = false,
        drawChunkGrid = false,
        filterMode = FilterMode.Point,
    };
}

public readonly struct MinimapTextureResult
{
    public readonly Texture2D Texture;
    public readonly int[] RegionIdsByPixel;
    public readonly int TextureSize;

    public MinimapTextureResult(Texture2D texture, int[] regionIdsByPixel, int textureSize)
    {
        Texture = texture;
        RegionIdsByPixel = regionIdsByPixel;
        TextureSize = textureSize;
    }
}

public readonly struct MinimapTextureSetResult
{
    public readonly Texture2D RegionTexture;
    public readonly Texture2D BiomeTexture;
    public readonly int[] RegionIdsByPixel;
    public readonly int TextureSize;

    public MinimapTextureSetResult(Texture2D regionTexture, Texture2D biomeTexture, int[] regionIdsByPixel, int textureSize)
    {
        RegionTexture = regionTexture;
        BiomeTexture = biomeTexture;
        RegionIdsByPixel = regionIdsByPixel;
        TextureSize = textureSize;
    }
}

public readonly struct MinimapGenerationProgress
{
    public readonly float Value;
    public readonly string Message;

    public MinimapGenerationProgress(float value, string message)
    {
        Value = Mathf.Clamp01(value);
        Message = message;
    }
}
