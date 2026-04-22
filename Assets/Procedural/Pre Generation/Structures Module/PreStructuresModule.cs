using System.Collections.Generic;

public class PreStructuresModule : IPreGeneratorModule<List<StructureData>>
{
    public List<StructureData> Generate()
    {
        var result = new List<StructureData>();
        var dimension = WorldParameters.WorldDimension;

        for (var x = 0; x < dimension; x++)
        for (var y = 0; y < dimension; y++)
            result.AddRange(StructureUtil.GetStructuresByChunkId(x, y));

        return result;
    }
}
