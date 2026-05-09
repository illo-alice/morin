public class DeliverEnergyGoal : GoalBase, IGoalStructureTarget
{
    public EnergyType? EnergyType { get; }
    public int? FunnelId { get; }
    public int? TargetStructureId => FunnelId;
    public string TargetStructureTypeId => FunnelId.HasValue ? StructureTypeIds.Funnel : null;
    public System.Type TargetStructureFeatureType => typeof(FunnelFeature);

    public override string DisplayName => GetDeliverText();

    public DeliverEnergyGoal(decimal initialValue, decimal finishedValue, EnergyType? energyType = null, int? funnelId = null)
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
            ? $"Deliver {Progress.FinishedValue:0.##} {EnergyType.Value} energy to {GetFunnelText()}"
            : $"Deliver {Progress.FinishedValue:0.##} energy to {GetFunnelText()}";
    }

    private string GetFunnelText()
    {
        return FunnelId.HasValue ? "a specific funnel" : "a funnel";
    }

}
