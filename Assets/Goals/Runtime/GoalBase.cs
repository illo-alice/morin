using System;

public abstract class GoalBase : IGoal
{
    public Type GoalType => GetType();
    public string BarText => $"{Progress.Value:0.#}/{Progress.FinishedValue:0.#}";
    public abstract string DisplayName { get; }
    public GoalProgress Progress { get; protected set; }

    public abstract bool CanGenerate(GoalGenerationContext context);
    public abstract bool ConflictsWith(IGoal other);
}
