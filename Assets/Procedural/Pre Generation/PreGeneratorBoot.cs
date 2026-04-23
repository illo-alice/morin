using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class PreGeneratorBoot : MonoBehaviour, IProgressBootable
{
    public int BootSequenceNumber => 1;

    public readonly UnityEvent<PreGeneratorData> OnDataReady = new();
    public readonly UnityEvent<PreGenerationProgress> OnProgressChanged = new();

    public PreGeneratorData currentData;
    
    public void Boot()
    {
        StartCoroutine(BootRoutine(null));
    }

    public IEnumerator BootRoutine(System.Action<BootProgress> onProgress)
    {
        var data = new PreGeneratorData
        {
            buildings = new List<BuildingData>(),
            structures = new List<StructureData>(),
        };

        var dimension = WorldParameters.WorldDimension;
        var totalChunks = dimension * dimension;
        var processedChunks = 0;

        for (var x = 0; x < dimension; x++)
        for (var y = 0; y < dimension; y++)
        {
            var chunkId = new Vector2Int(x, y);
            var props = ChunkUtil.GetPropsByChunkId(chunkId);

            if (props != null)
            {
                var buildingIndex = 0;

                for (var propIndex = 0; propIndex < props.Length; propIndex++)
                {
                    var prop = props[propIndex];

                    if (prop.PropType == PropType.Building)
                    {
                        data.buildings.Add(BuildingUtil.CreateBuildingData(x, y, buildingIndex, prop));
                        buildingIndex++;
                    }

                    if (PropTypeUtil.IsGoalStructureType(prop.PropType))
                        data.structures.Add(StructureUtil.CreateStructureData(prop));
                }
            }

            processedChunks++;
            var progress = new PreGenerationProgress(
                processedChunks / (float)totalChunks,
                $"Pre-generating world {processedChunks}/{totalChunks}"
            );

            OnProgressChanged.Invoke(progress);
            onProgress?.Invoke(new BootProgress(progress.Value, progress.Message));

            yield return null;
        }

        currentData = data;
        OnDataReady.Invoke(data);
        
        Debug.Log("Start Waiting To Clear Data");
        
        yield return new WaitForSeconds(10f);

        EndPreGeneration();
        
        Debug.Log("Data Cleared");
    }
    
    public void EndPreGeneration()
    {
        currentData = null;
    }
}

public class PreGeneratorData
{
    public List<BuildingData> buildings;
    public List<StructureData> structures;
}
