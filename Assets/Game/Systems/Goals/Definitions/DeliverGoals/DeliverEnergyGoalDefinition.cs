using UnityEngine;

[CreateAssetMenu(fileName = "DeliverEnergyGoalDefinition", menuName = "Goals/Deliver Energy Goal")]
public class DeliverEnergyGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1)] private int _minAmountCents = 100;
    [SerializeField, Min(1)] private int _maxAmountCents = 1000;
    [SerializeField] private bool _canRequireSpecificType = true;
    [SerializeField] private bool _canRequireSpecificFunnel = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmountCents, _maxAmountCents);
        var amount = EnergyVector.ToDecimal(context.Range(_minAmountCents, maxAmount + 1, 301));

        return new DeliverEnergyGoal(0m, amount, GetRandomEnergyType(context), GetRandomFunnelId(context));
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

        var availableIds = context.GetAvailableStructureIds<FunnelFeature>();
        return availableIds.Count == 0 ? null : availableIds[context.Range(0, availableIds.Count, 305)];
    }
}
