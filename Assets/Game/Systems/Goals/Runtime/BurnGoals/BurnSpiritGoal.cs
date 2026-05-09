public class BurnSpiritGoal : GoalBase, IGoalStructureTarget
{
    public SpiritType? SpiritType { get; }
    public int? FurnaceId { get; }
    public int? TargetStructureId => FurnaceId;
    public string TargetStructureTypeId => FurnaceId.HasValue ? StructureTypeIds.Furnace : null;
    public System.Type TargetStructureFeatureType => typeof(FurnaceFeature);

    public override string DisplayName =>
        $"{GetBurnText()}{GetFurnaceText()}";

    public BurnSpiritGoal(decimal initialValue, decimal finishedValue, SpiritType? spiritType = null, int? furnaceId = null)
    {
        SpiritType = spiritType;
        FurnaceId = furnaceId;
        Progress = new GoalProgress(initialValue, finishedValue, this);
    }

    public override bool CanGenerate(GoalGenerationContext context)
    {
        return context.CanBurnSpirits((int)Progress.FinishedValue, SpiritType, FurnaceId);
    }

    public override bool TryReserveResources(GoalGenerationContext context)
    {
        return context.TryReserveBurnSpirits((int)Progress.FinishedValue, SpiritType, FurnaceId);
    }

    public override bool ConflictsWith(IGoal other)
    {
        if (other is not BurnSpiritGoal burnGoal)
            return false;

        return FiltersConflict(SpiritType, burnGoal.SpiritType) &&
               FiltersConflict(FurnaceId, burnGoal.FurnaceId);
    }

    private string GetBurnText()
    {
        return SpiritType.HasValue
            ? $"Burn {Progress.FinishedValue:0.##} {SpiritType.Value} spirits"
            : $"Burn {Progress.FinishedValue:0.##} spirits";
    }

    private string GetFurnaceText()
    {
        return FurnaceId.HasValue ? " in a specific furnace" : string.Empty;
    }

}
