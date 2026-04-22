using UnityEngine;

[CreateAssetMenu(fileName = "BurnSpiritGoalDefinition", menuName = "Goals/Burn Spirit Goal")]
public class BurnSpiritGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1)] private int _minAmount = 3;
    [SerializeField, Min(1)] private int _maxAmount = 10;
    [SerializeField] private bool _canRequireSpecificType = true;
    [SerializeField] private bool _canRequireSpecificFurnace = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmount, _maxAmount);
        var amount = context.Range(_minAmount, maxAmount + 1, 201);

        return new BurnSpiritGoal(0, amount, GetRandomSpiritType(context), GetRandomFurnaceId(context));
    }

    private SpiritType? GetRandomSpiritType(GoalGenerationContext context)
    {
        if (!_canRequireSpecificType || context.Value01(202) < 0.5f)
            return null;

        var availableTypes = GoalGenerationRandom.GetAvailableSpiritTypes(context);
        return availableTypes.Count == 0 ? null : availableTypes[context.Range(0, availableTypes.Count, 203)];
    }

    private int? GetRandomFurnaceId(GoalGenerationContext context)
    {
        if (!_canRequireSpecificFurnace || context.Value01(204) < 0.5f)
            return null;

        var availableIds = context.GetAvailableStructureIds(PropType.Furnace);
        return availableIds.Count == 0 ? null : availableIds[context.Range(0, availableIds.Count, 205)];
    }
}
