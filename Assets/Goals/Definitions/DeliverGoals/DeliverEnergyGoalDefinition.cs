using UnityEngine;

[CreateAssetMenu(fileName = "DeliverEnergyGoalDefinition", menuName = "Goals/Deliver Energy Goal")]
public class DeliverEnergyGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1f)] private float _minAmount = 50f;
    [SerializeField, Min(1f)] private float _maxAmount = 150f;
    [SerializeField] private bool _canRequireSpecificType = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmount, _maxAmount);
        var amount = context.Range(_minAmount, maxAmount, 301);

        return new DeliverEnergyGoal(0, amount, GetRandomEnergyType(context));
    }

    private EnergyType? GetRandomEnergyType(GoalGenerationContext context)
    {
        if (!_canRequireSpecificType || context.Value01(302) < 0.5f)
            return null;

        var availableTypes = GoalGenerationRandom.GetAvailableEnergyTypes(context);
        return availableTypes.Count == 0 ? null : availableTypes[context.Range(0, availableTypes.Count, 303)];
    }
}
