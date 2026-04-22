using UnityEngine;

[CreateAssetMenu(fileName = "BurnSpiritGoalDefinition", menuName = "Goals/Burn Spirit Goal")]
public class BurnSpiritGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1)] private int _minAmount = 3;
    [SerializeField, Min(1)] private int _maxAmount = 10;
    [SerializeField] private bool _canRequireSpecificType = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmount, _maxAmount);
        var amount = context.Range(_minAmount, maxAmount + 1, 201);

        return new BurnSpiritGoal(0, amount, GetRandomSpiritType(context));
    }

    private SpiritType? GetRandomSpiritType(GoalGenerationContext context)
    {
        if (!_canRequireSpecificType || context.Value01(202) < 0.5f)
            return null;

        var availableTypes = GoalGenerationRandom.GetAvailableSpiritTypes(context);
        return availableTypes.Count == 0 ? null : availableTypes[context.Range(0, availableTypes.Count, 203)];
    }
}
