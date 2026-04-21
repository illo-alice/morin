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
