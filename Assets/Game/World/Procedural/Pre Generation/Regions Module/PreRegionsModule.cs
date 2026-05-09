using System.Collections.Generic;
using UnityEngine;

public class PreRegionsModule : PreGeneratorModule<RegionPreGenerationData>
{
    public override string DisplayName => "regions";

    public override RegionPreGenerationData Generate()
    {
        var step = Mathf.Max(1, WorldParameters.ChunkSize / 4);
        var regions = BiomeUtil.GetBiomeRegions(step);

        return new RegionPreGenerationData(
            regions,
            RegionGraphUtil.BuildRegionNeighbors(regions)
        );
    }
}

public class RegionPreGenerationData
{
    public readonly Dictionary<int, Region> regions;
    public readonly Dictionary<int, List<int>> neighborsByRegion;

    public RegionPreGenerationData(
        Dictionary<int, Region> regions,
        Dictionary<int, List<int>> neighborsByRegion)
    {
        this.regions = regions ?? new Dictionary<int, Region>();
        this.neighborsByRegion = neighborsByRegion ?? new Dictionary<int, List<int>>();
    }
}
