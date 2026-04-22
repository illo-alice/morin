using UnityEngine;

public abstract class GoalDefinition : ScriptableObject
{
    [SerializeField, Min(1)] private int _weight = 1;

    public int Weight => _weight;

    public abstract IGoal CreateGoal(GoalGenerationContext context);
}
