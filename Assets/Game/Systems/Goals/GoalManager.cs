using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GoalManager : MonoBehaviour, IProgressBootable
{
    [SerializeField] private int _bootSequenceNumber = 3;
    [SerializeField] private PreGeneratorBoot _preGenerator;
    [SerializeField] private List<GoalDefinition> _goalDefinitions = new();
    [SerializeField, Min(0)] private int _goalsCount = 3;
    [SerializeField, Min(1)] private int _maxGenerationAttempts = 100;
    [SerializeField] private GoalGenerationBiomeExclusion _excludedBuildingBiomes = new();

    private readonly Dictionary<Type, List<IGoal>> _goalsByType = new();
    private readonly List<IGoal> _goals = new();

    public IReadOnlyList<IGoal> Goals => _goals;
    public GoalGenerationBiomeExclusion ExcludedBuildingBiomes => _excludedBuildingBiomes;

    public int BootSequenceNumber => _bootSequenceNumber;

    public static GoalManager Instance { get; private set; }

    private void OnDestroy()
    {
        UnsubscribeGoalEvents();

        if (Instance == this)
            Instance = null;
    }
    
    public void Boot()
    {
        Instance = this;
        SubscribeGoalEvents();
        GenerateGoals(_preGenerator != null ? _preGenerator.currentData : null);
    }

    public IEnumerator BootRoutine(Action<BootProgress> onProgress)
    {
        Instance = this;
        SubscribeGoalEvents();
        
        onProgress?.Invoke(new BootProgress(0f, "Preparing goal generation"));
        yield return null;

        if (_preGenerator == null)
        {
            Debug.LogWarning($"{nameof(GoalManager)} requires a reference to {nameof(PreGeneratorBoot)}.");
            onProgress?.Invoke(new BootProgress(1f, "Goal generation skipped"));
            yield break;
        }

        if (_preGenerator.currentData == null)
        {
            Debug.LogWarning($"{nameof(GoalManager)} did not receive pre-generated world data in time.");
            onProgress?.Invoke(new BootProgress(1f, "Goal generation skipped"));
            yield break;
        }

        onProgress?.Invoke(new BootProgress(0.25f, "Generating goals"));
        yield return null;

        GenerateGoals(_preGenerator.currentData);

        onProgress?.Invoke(new BootProgress(1f, $"Generated {_goals.Count} goals"));
        yield return null;
    }

    private void GenerateGoals(PreGeneratorData data)
    {
        _goals.Clear();
        _goalsByType.Clear();
        var buildingsCount = data?.Get<List<BuildingData>>()?.Count ?? 0;
        var structuresCount = data?.Get<List<StructureData>>()?.Count ?? 0;

        Debug.Log(
            $"Generating goals. Buildings: {buildingsCount}, " +
            $"Structures: {structuresCount}, " +
            $"Definitions: {_goalDefinitions.Count}, Target: {_goalsCount}"
        );

        var context = GoalGenerationContext.FromPreGeneratorData(data, _excludedBuildingBiomes);

        for (var attempt = 0; _goals.Count < _goalsCount && attempt < _maxGenerationAttempts; attempt++)
            TryGenerateGoal(context);

        Debug.Log($"Generated {_goals.Count}/{_goalsCount} goals in up to {_maxGenerationAttempts} attempts.");

        if (_goals.Count == 0)
            Debug.LogWarning("No goals were generated. Check that goal definitions are assigned and pre-generation produced enough structures/resources.");
    }

    public void SetExcludePurpleBiomeBuildings(bool exclude)
    {
        SetExcludeBiomeBuildings(BiomeType.Purple, exclude);
    }

    public void SetExcludeYellowBiomeBuildings(bool exclude)
    {
        SetExcludeBiomeBuildings(BiomeType.Yellow, exclude);
    }

    public void SetExcludeRedBiomeBuildings(bool exclude)
    {
        SetExcludeBiomeBuildings(BiomeType.Red, exclude);
    }

    public void SetExcludeBiomeBuildings(BiomeType biomeType, bool exclude)
    {
        _excludedBuildingBiomes ??= new GoalGenerationBiomeExclusion();
        _excludedBuildingBiomes.SetExcluded(biomeType, exclude);
    }

    public void RegenerateGoals()
    {
        GenerateGoals(_preGenerator != null ? _preGenerator.currentData : null);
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

    private void SubscribeGoalEvents()
    {
        StructureGoalEventBus.SpiritBurned -= OnSpiritBurned;
        StructureGoalEventBus.SpiritHeld -= OnSpiritHeld;
        StructureGoalEventBus.EnergyConsumed -= OnEnergyConsumed;

        StructureGoalEventBus.SpiritBurned += OnSpiritBurned;
        StructureGoalEventBus.SpiritHeld += OnSpiritHeld;
        StructureGoalEventBus.EnergyConsumed += OnEnergyConsumed;
    }

    private void UnsubscribeGoalEvents()
    {
        StructureGoalEventBus.SpiritBurned -= OnSpiritBurned;
        StructureGoalEventBus.SpiritHeld -= OnSpiritHeld;
        StructureGoalEventBus.EnergyConsumed -= OnEnergyConsumed;
    }

    private void OnSpiritBurned(SpiritStructureGoalEvent eventData)
    {
        for (var i = 0; i < _goals.Count; i++)
        {
            if (_goals[i] is not BurnSpiritGoal goal)
                continue;

            if (goal.SpiritType.HasValue && goal.SpiritType.Value != eventData.SpiritType)
                continue;

            if (goal.FurnaceId.HasValue && goal.FurnaceId.Value != eventData.StructureId)
                continue;

            goal.Progress.Value += 1m;
        }
    }

    private void OnSpiritHeld(SpiritHeldStructureGoalEvent eventData)
    {
        for (var i = 0; i < _goals.Count; i++)
        {
            if (_goals[i] is not HoldSpiritGoal goal)
                continue;

            if (goal.SpiritType.HasValue && goal.SpiritType.Value != eventData.SpiritType)
                continue;

            if (goal.CageId.HasValue && goal.CageId.Value != eventData.StructureId)
                continue;

            goal.AddProgress(1, eventData.HoldSeconds);
        }
    }

    private void OnEnergyConsumed(EnergyConsumedStructureGoalEvent eventData)
    {
        for (var i = 0; i < _goals.Count; i++)
        {
            if (_goals[i] is not DeliverEnergyGoal goal)
                continue;

            if (goal.EnergyType.HasValue && goal.EnergyType.Value != eventData.EnergyType)
                continue;

            if (goal.FunnelId.HasValue && goal.FunnelId.Value != eventData.StructureId)
                continue;

            goal.Progress.Value += EnergyVector.ToDecimal(eventData.AmountCents);
        }
    }
}
