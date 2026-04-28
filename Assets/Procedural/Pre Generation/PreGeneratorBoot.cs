using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PreGeneratorBoot : MonoBehaviour, IProgressBootable
{
    [SerializeField] private int _bootSequenceNumber = 1;

    public int BootSequenceNumber => _bootSequenceNumber;

    public readonly UnityEvent<PreGeneratorData> OnDataReady = new();
    public readonly UnityEvent<PreGenerationProgress> OnProgressChanged = new();

    public PreGeneratorData currentData;

    private readonly List<IPreGeneratorModule> _modules = new()
    {
        new PreRegionsModule(),
        new PreBuildingsModule(),
        new PreStructuresModule(),
    };
    
    public void Boot()
    {
        StartCoroutine(BootRoutine(null));
    }

    public IEnumerator BootRoutine(System.Action<BootProgress> onProgress)
    {
        currentData = null;
        var data = new PreGeneratorData();

        yield return PreGenerator.GenerateRoutine(
            data,
            _modules,
            progress =>
            {
                OnProgressChanged.Invoke(progress);
                onProgress?.Invoke(new BootProgress(progress.Value, progress.Message));
            }
        );

        if (_modules.Count == 0)
        {
            currentData = data;
            OnDataReady.Invoke(data);
            yield break;
        }

        currentData = data;
        OnDataReady.Invoke(data);
    }
    
    public void ClearAllocatedForData()
    {
        currentData = null;
    }
}
