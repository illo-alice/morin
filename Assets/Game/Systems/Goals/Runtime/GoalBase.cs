using System;

public abstract class GoalBase : IGoal
{
    public Type GoalType => GetType();
    public string BarText => $"{Progress.Value:0.##}/{Progress.FinishedValue:0.##}";
    public abstract string DisplayName { get; }
    public GoalProgress Progress { get; protected set; }

    public abstract bool CanGenerate(GoalGenerationContext context);
    public abstract bool TryReserveResources(GoalGenerationContext context);
    public abstract bool ConflictsWith(IGoal other);

    protected static bool FiltersConflict<T>(T? first, T? second)
        where T : struct
    {
        if (!first.HasValue && !second.HasValue)
            return true;

        if (!first.HasValue || !second.HasValue)
            return false;

        return first.Value.Equals(second.Value);
    }
}
