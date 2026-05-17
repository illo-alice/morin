public interface ISaveable
{
    bool TryCaptureSave(out string json);
    void RestoreSave(string json);
}

public interface ISaveKeyProvider
{
    string SaveKey { get; }
}

[System.Obsolete("Use ISaveable instead.")]
public interface ISaveAble
{
    string Save();
}
