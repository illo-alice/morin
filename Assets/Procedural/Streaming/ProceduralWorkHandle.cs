using System;

public sealed class ProceduralWorkHandle
{
    public bool IsCancelled { get; private set; }
    public bool IsDone { get; private set; }

    public event Action Completed;

    public void Cancel()
    {
        IsCancelled = true;
    }

    internal void Complete()
    {
        if (IsDone)
            return;

        IsDone = true;
        Completed?.Invoke();
        Completed = null;
    }
}
