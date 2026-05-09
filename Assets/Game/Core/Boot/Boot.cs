using System.Collections.Generic;
using System.Linq;
using System.Collections;
using System;
using UnityEngine.Events;
using UnityEngine;

public class Boot : MonoBehaviour, IBootProgressSource
{
    public readonly UnityEvent<BootProgress> OnProgressChanged = new();
    public readonly UnityEvent OnBootFinished = new();
    public bool Finished { get; private set; }
    public bool IsFinished => Finished;
    public event Action<BootProgress> ProgressChanged;
    public event Action FinishedEvent;
    event Action IBootProgressSource.Finished
    {
        add => FinishedEvent += value;
        remove => FinishedEvent -= value;
    }

    private List<IBootable> _bootables;

    private void Awake()
    {
        G.Register<IBootProgressSource>(this);
    }

    private void OnDestroy()
    {
        G.Unregister<IBootProgressSource>(this);
    }

    private void Start()
    {
        CollectBootables();
        StartCoroutine(BootRoutine());
    }

    private void CollectBootables()
    {
        _bootables = GetComponentsInChildren<IBootable>().ToList();
        _bootables.Sort((first, second) =>
        {
            if (first.BootSequenceNumber > second.BootSequenceNumber)
            {
                return 1;
            }
            if (first.BootSequenceNumber < second.BootSequenceNumber)
            {
                return -1;
            }

            return 0;
        });
    }

    private IEnumerator BootRoutine()
    {
        for (var i = 0; i < _bootables.Count; i++)
        {
            var bootable = _bootables[i];

            if (bootable is IProgressBootable progressBootable)
            {
                yield return progressBootable.BootRoutine(progress =>
                    ReportProgress(new BootProgress((i + progress.Value) / _bootables.Count, progress.Message)));

                continue;
            }

            bootable.Boot();
            ReportProgress(new BootProgress((i + 1f) / _bootables.Count, bootable.GetType().Name));
            yield return null;
        }

        Finished = true;
        FinishedEvent?.Invoke();
        OnBootFinished.Invoke();
    }

    private void ReportProgress(BootProgress progress)
    {
        ProgressChanged?.Invoke(progress);
        OnProgressChanged.Invoke(progress);
    }
}

public interface IBootable
{
    int BootSequenceNumber { get; }
    void Boot();
}

public interface IProgressBootable : IBootable
{
    IEnumerator BootRoutine(System.Action<BootProgress> onProgress);
}

public readonly struct BootProgress
{
    public readonly float Value;
    public readonly string Message;

    public BootProgress(float value, string message)
    {
        Value = Mathf.Clamp01(value);
        Message = message;
    }
}
