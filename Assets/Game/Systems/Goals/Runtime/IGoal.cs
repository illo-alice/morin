using System;

public interface IGoal
{
    Type GoalType { get; }
    string BarText { get; }
    string DisplayName { get; }
    GoalProgress Progress { get; }

    bool CanGenerate(GoalGenerationContext context);
    bool TryReserveResources(GoalGenerationContext context);
    bool ConflictsWith(IGoal other);
}

public interface IGoalStructureTarget
{
    int? TargetStructureId { get; }
    string TargetStructureTypeId { get; }
    Type TargetStructureFeatureType { get; }
}
