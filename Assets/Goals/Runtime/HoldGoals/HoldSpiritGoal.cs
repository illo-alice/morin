public class HoldSpiritGoal : GoalBase
{
    public SpiritType? SpiritType { get; }

    private readonly float _holdTime;

    public float HoldTime => _holdTime;

    public override string DisplayName =>
        SpiritType.HasValue
            ? $"Hold {Progress.FinishedValue:0.#} {SpiritType.Value} spirits for {_holdTime:0.#} seconds"
            : $"Hold {Progress.FinishedValue:0.#} spirits for {_holdTime:0.#} seconds";

    public HoldSpiritGoal(float holdTime, float initialValue, float finishedValue, SpiritType? spiritType = null)
    {
        _holdTime = holdTime;
        SpiritType = spiritType;
        Progress = new GoalProgress(initialValue, finishedValue, this);
    }

    public override bool CanGenerate(GoalGenerationContext context)
    {
        var amount = (int)Progress.FinishedValue;

        return SpiritType.HasValue
            ? context.HasSpirits(amount, SpiritType.Value)
            : context.HasAnySpirits(amount);
    }

    public override bool ConflictsWith(IGoal other)
    {
        if (other is not HoldSpiritGoal holdGoal)
            return false;

        if (!SpiritType.HasValue && !holdGoal.SpiritType.HasValue)
            return true;

        if (!SpiritType.HasValue || !holdGoal.SpiritType.HasValue)
            return false;

        return SpiritType.Value == holdGoal.SpiritType.Value;
    }

    public void AddProgress(int spiritCount, float holdTime)
    {
        var holdPart = holdTime / _holdTime;
        var totalSpirits = holdPart * spiritCount;

        Progress.Value += totalSpirits;
    }
}
