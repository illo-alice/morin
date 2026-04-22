public static class PreGenerator
{
    public static TData Generate<TModule, TData>() where TModule : IPreGeneratorModule<TData>, new()
    {
        var module = new TModule();

        return module.Generate();
    }
}

public interface IPreGeneratorModule<out TData>
{
    TData Generate();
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
