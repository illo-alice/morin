using System;
using System.Collections.Generic;
using UnityEngine;

public class GoalManager : MonoBehaviour
{
    [SerializeField] private PreGeneratorBoot _preGenerator;
    [SerializeField] private List<GoalDefinition> _goalDefinitions = new();
    [SerializeField, Min(0)] private int _goalsCount = 3;
    [SerializeField, Min(1)] private int _maxGenerationAttempts = 100;

    private readonly Dictionary<Type, List<IGoal>> _goalsByType = new();
    private readonly List<IGoal> _goals = new();

    public IReadOnlyList<IGoal> Goals => _goals;

    public void Awake()
    {
        if (_preGenerator.currentData == null)
            _preGenerator.OnDataReady.AddListener(GenerateGoals);
        else
            GenerateGoals(_preGenerator.currentData);
    }

    private void GenerateGoals(PreGeneratorData data)
    {
        _goals.Clear();
        _goalsByType.Clear();

        Debug.Log(
            $"Generating goals. Buildings: {data?.buildings?.Count ?? 0}, " +
            $"Structures: {data?.structures?.Count ?? 0}, " +
            $"Definitions: {_goalDefinitions.Count}, Target: {_goalsCount}"
        );

        var context = GoalGenerationContext.FromPreGeneratorData(data);

        for (var attempt = 0; _goals.Count < _goalsCount && attempt < _maxGenerationAttempts; attempt++)
            TryGenerateGoal(context);

        Debug.Log($"Generated {_goals.Count}/{_goalsCount} goals in up to {_maxGenerationAttempts} attempts.");

        if (_goals.Count == 0)
            Debug.LogWarning("No goals were generated. Check that goal definitions are assigned and pre-generation produced enough structures/resources.");
    }

    private bool TryGenerateGoal(GoalGenerationContext context)
    {
        var definition = GoalGenerationRandom.GetWeightedRandomDefinition(_goalDefinitions, context);

        if (definition == null)
            return false;

        var goal = definition.CreateGoal(context);

        if (goal == null)
            return false;

        if (HasConflict(goal))
            return false;

        if (!goal.CanGenerate(context))
            return false;

        if (!goal.TryReserveResources(context))
            return false;

        AddGoal(goal);
        return true;
    }

    private bool HasConflict(IGoal goal)
    {
        if (!_goalsByType.TryGetValue(goal.GoalType, out var sameTypeGoals))
            return false;

        foreach (var sameTypeGoal in sameTypeGoals)
        {
            if (goal.ConflictsWith(sameTypeGoal) || sameTypeGoal.ConflictsWith(goal))
                return true;
        }

        return false;
    }

    private void AddGoal(IGoal goal)
    {
        _goals.Add(goal);
        Debug.Log($"Generated goal: {goal.DisplayName} [{goal.BarText}] ({goal.GoalType.Name})");

        if (!_goalsByType.TryGetValue(goal.GoalType, out var sameTypeGoals))
        {
            sameTypeGoals = new List<IGoal>();
            _goalsByType[goal.GoalType] = sameTypeGoals;
        }

        sameTypeGoals.Add(goal);
    }
}
