using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class PreGenerator
{
    public static PreGeneratorData Generate(
        IReadOnlyList<IPreGeneratorModule> modules,
        Action<PreGenerationProgress> onProgress = null)
    {
        var data = new PreGeneratorData();

        if (modules == null || modules.Count == 0)
        {
            onProgress?.Invoke(new PreGenerationProgress(1f, "Pre-generation skipped"));
            return data;
        }

        for (var i = 0; i < modules.Count; i++)
        {
            var module = modules[i];

            if (module == null)
                continue;

            module.Generate(data);

            var progress = new PreGenerationProgress(
                (i + 1) / (float)modules.Count,
                $"Pre-generated {module.DisplayName}"
            );

            onProgress?.Invoke(progress);
        }

        return data;
    }

    public static IEnumerator GenerateRoutine(
        PreGeneratorData data,
        IReadOnlyList<IPreGeneratorModule> modules,
        Action<PreGenerationProgress> onProgress = null)
    {
        data ??= new PreGeneratorData();

        if (modules == null || modules.Count == 0)
        {
            onProgress?.Invoke(new PreGenerationProgress(1f, "Pre-generation skipped"));
            yield break;
        }

        for (var i = 0; i < modules.Count; i++)
        {
            var module = modules[i];

            if (module == null)
                continue;

            module.Generate(data);

            var progress = new PreGenerationProgress(
                (i + 1) / (float)modules.Count,
                $"Pre-generated {module.DisplayName}"
            );

            onProgress?.Invoke(progress);
            yield return null;
        }
    }

    public static TData Generate<TModule, TData>() where TModule : IPreGeneratorModule<TData>, new()
    {
        var module = new TModule();

        return module.Generate();
    }
}

public interface IPreGeneratorModule
{
    string DisplayName { get; }
    void Generate(PreGeneratorData data);
}

public interface IPreGeneratorModule<out TData>
{
    TData Generate();
}

public abstract class PreGeneratorModule<TData> : IPreGeneratorModule, IPreGeneratorModule<TData> where TData : class
{
    public virtual string DisplayName => GetType().Name;

    public abstract TData Generate();

    public void Generate(PreGeneratorData data)
    {
        if (data == null)
        {
            Debug.LogWarning($"{DisplayName} could not store generated data because the target container is null.");
            return;
        }

        data.Set(Generate());
    }
}

public class PreGeneratorData
{
    private readonly Dictionary<Type, object> _entries = new();

    public IReadOnlyDictionary<Type, object> Entries => _entries;

    public void Set<TData>(TData value) where TData : class
    {
        if (value == null)
        {
            _entries.Remove(typeof(TData));
            return;
        }

        _entries[typeof(TData)] = value;
    }

    public bool TryGet<TData>(out TData value) where TData : class
    {
        if (_entries.TryGetValue(typeof(TData), out var entry) && entry is TData typedEntry)
        {
            value = typedEntry;
            return true;
        }

        value = null;
        return false;
    }

    public TData Get<TData>() where TData : class
    {
        return TryGet(out TData value) ? value : null;
    }

}

public readonly struct PreGenerationProgress
{
    public readonly float Value;
    public readonly string Message;

    public PreGenerationProgress(float value, string message)
    {
        Value = UnityEngine.Mathf.Clamp01(value);
        Message = message;
    }
}
