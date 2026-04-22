public class DeliverEnergyGoal : GoalBase
{
    public EnergyType? EnergyType { get; }

    public override string DisplayName =>
        EnergyType.HasValue
            ? $"Deliver {Progress.FinishedValue:0.#} {EnergyType.Value} energy to the funnel"
            : $"Deliver {Progress.FinishedValue:0.#} energy to the funnel";

    public DeliverEnergyGoal(float initialValue, float finishedValue, EnergyType? energyType = null)
    {
        EnergyType = energyType;
        Progress = new GoalProgress(initialValue, finishedValue, this);
    }

    public override bool CanGenerate(GoalGenerationContext context)
    {
        return EnergyType.HasValue
            ? context.HasEnergy(Progress.FinishedValue, EnergyType.Value)
            : context.HasAnyEnergy(Progress.FinishedValue);
    }

    public override bool ConflictsWith(IGoal other)
    {
        if (other is not DeliverEnergyGoal deliverGoal)
            return false;

        if (!EnergyType.HasValue && !deliverGoal.EnergyType.HasValue)
            return true;

        if (!EnergyType.HasValue || !deliverGoal.EnergyType.HasValue)
            return false;

        return EnergyType.Value == deliverGoal.EnergyType.Value;
    }
}
