public class DeliverEnergyGoal : GoalBase
{
    public EnergyType? EnergyType { get; }
    public int? FunnelId { get; }

    public override string DisplayName =>
        $"{GetDeliverText()}{GetFunnelText()}";

    public DeliverEnergyGoal(float initialValue, float finishedValue, EnergyType? energyType = null, int? funnelId = null)
    {
        EnergyType = energyType;
        FunnelId = funnelId;
        Progress = new GoalProgress(initialValue, finishedValue, this);
    }

    public override bool CanGenerate(GoalGenerationContext context)
    {
        return context.CanDeliverEnergy(Progress.FinishedValue, EnergyType, FunnelId);
    }

    public override bool TryReserveResources(GoalGenerationContext context)
    {
        return context.TryReserveDeliverEnergy(Progress.FinishedValue, EnergyType, FunnelId);
    }

    public override bool ConflictsWith(IGoal other)
    {
        if (other is not DeliverEnergyGoal deliverGoal)
            return false;

        return FiltersConflict(EnergyType, deliverGoal.EnergyType) &&
               FiltersConflict(FunnelId, deliverGoal.FunnelId);
    }

    private string GetDeliverText()
    {
        return EnergyType.HasValue
            ? $"Deliver {Progress.FinishedValue:0.#} {EnergyType.Value} energy to the funnel"
            : $"Deliver {Progress.FinishedValue:0.#} energy to the funnel";
    }

    private string GetFunnelText()
    {
        return FunnelId.HasValue ? $" #{FunnelId.Value}" : string.Empty;
    }

}
