using System;

public interface IBootProgressSource
{
    event Action<BootProgress> ProgressChanged;
    event Action Finished;
    bool IsFinished { get; }
}
