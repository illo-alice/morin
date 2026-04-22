using UnityEngine;

[CreateAssetMenu(fileName = "DeliverEnergyGoalDefinition", menuName = "Goals/Deliver Energy Goal")]
public class DeliverEnergyGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1f)] private float _minAmount = 1f;
    [SerializeField, Min(1f)] private float _maxAmount = 10f;
    [SerializeField] private bool _canRequireSpecificType = true;
    [SerializeField] private bool _canRequireSpecificFunnel = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmount, _maxAmount);
        var amount = context.Range(_minAmount, maxAmount, 301);

        return new DeliverEnergyGoal(0, amount, GetRandomEnergyType(context), GetRandomFunnelId(context));
    }

    private EnergyType? GetRandomEnergyType(GoalGenerationContext context)
    {
        if (!_canRequireSpecificType || context.Value01(302) < 0.5f)
            return null;

        var availableTypes = GoalGenerationRandom.GetAvailableEnergyTypes(context);
        return availableTypes.Count == 0 ? null : availableTypes[context.Range(0, availableTypes.Count, 303)];
    }

    private int? GetRandomFunnelId(GoalGenerationContext context)
    {
        if (!_canRequireSpecificFunnel || context.Value01(304) < 0.5f)
            return null;

        var availableIds = context.GetAvailableStructureIds(PropType.Funnel);
        return availableIds.Count == 0 ? null : availableIds[context.Range(0, availableIds.Count, 305)];
    }
}
