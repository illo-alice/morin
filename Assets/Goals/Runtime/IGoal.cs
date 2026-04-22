using System;

public interface IGoal
{
    Type GoalType { get; }
    string BarText { get; }
    string DisplayName { get; }
    GoalProgress Progress { get; }

    bool CanGenerate(GoalGenerationContext context);
    bool ConflictsWith(IGoal other);
}
