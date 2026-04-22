public class BurnSpiritGoal : GoalBase
{
    public SpiritType? SpiritType { get; }

    public override string DisplayName =>
        SpiritType.HasValue
            ? $"Burn {Progress.FinishedValue:0.#} {SpiritType.Value} spirits"
            : $"Burn {Progress.FinishedValue:0.#} spirits";

    public BurnSpiritGoal(float initialValue, float finishedValue, SpiritType? spiritType = null)
    {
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
        if (other is not BurnSpiritGoal burnGoal)
            return false;

        if (!SpiritType.HasValue && !burnGoal.SpiritType.HasValue)
            return true;

        if (!SpiritType.HasValue || !burnGoal.SpiritType.HasValue)
            return false;

        return SpiritType.Value == burnGoal.SpiritType.Value;
    }
}
