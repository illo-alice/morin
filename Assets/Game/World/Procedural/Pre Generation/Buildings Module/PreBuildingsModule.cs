using System.Collections.Generic;

public class PreBuildingsModule : PreGeneratorModule<List<BuildingData>>
{
    public override string DisplayName => "buildings";

    public override List<BuildingData> Generate()
    {
        var result = new List<BuildingData>();
        var dimension = WorldParameters.WorldDimension;

        for (int x = 0; x < dimension; x++)
        for (int y = 0; y < dimension; y++)
        {
            result.AddRange(BuildingUtil.GetBuildingsByChunkId(x, y));
        }
        
        return result;
    }
}
