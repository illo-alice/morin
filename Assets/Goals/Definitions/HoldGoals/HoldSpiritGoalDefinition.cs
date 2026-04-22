using UnityEngine;

[CreateAssetMenu(fileName = "HoldSpiritGoalDefinition", menuName = "Goals/Hold Spirit Goal")]
public class HoldSpiritGoalDefinition : GoalDefinition
{
    [SerializeField, Min(1)] private int _minAmount = 3;
    [SerializeField, Min(1)] private int _maxAmount = 10;
    [SerializeField, Min(0.1f)] private float _minHoldTime = 3f;
    [SerializeField, Min(0.1f)] private float _maxHoldTime = 10f;
    [SerializeField] private bool _canRequireSpecificType = true;
    [SerializeField] private bool _canRequireSpecificCage = true;

    public override IGoal CreateGoal(GoalGenerationContext context)
    {
        var maxAmount = Mathf.Max(_minAmount, _maxAmount);
        var maxHoldTime = Mathf.Max(_minHoldTime, _maxHoldTime);
        var amount = context.Range(_minAmount, maxAmount + 1, 401);
        var holdTime = context.Range(_minHoldTime, maxHoldTime, 402);

        return new HoldSpiritGoal(holdTime, 0, amount, GetRandomSpiritType(context), GetRandomCageId(context));
    }

    private SpiritType? GetRandomSpiritType(GoalGenerationContext context)
    {
        if (!_canRequireSpecificType || context.Value01(403) < 0.5f)
            return null;

        var availableTypes = GoalGenerationRandom.GetAvailableSpiritTypes(context);
        return availableTypes.Count == 0 ? null : availableTypes[context.Range(0, availableTypes.Count, 404)];
    }

    private int? GetRandomCageId(GoalGenerationContext context)
    {
        if (!_canRequireSpecificCage || context.Value01(405) < 0.5f)
            return null;

        var availableIds = context.GetAvailableStructureIds(PropType.Cage);
        return availableIds.Count == 0 ? null : availableIds[context.Range(0, availableIds.Count, 406)];
    }
}
