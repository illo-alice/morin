public class HoldSpiritGoal : GoalBase, IGoalStructureTarget
{
    public SpiritType? SpiritType { get; }
    public int? CageId { get; }
    public int? TargetStructureId => CageId;
    public string TargetStructureTypeId => CageId.HasValue ? StructureTypeIds.Cage : null;
    public System.Type TargetStructureFeatureType => typeof(CageFeature);

    private readonly float _holdTime;

    public float HoldTime => _holdTime;

    public override string DisplayName =>
        $"{GetHoldText()}{GetCageText()}";

    public HoldSpiritGoal(float holdTime, decimal initialValue, decimal finishedValue, SpiritType? spiritType = null, int? cageId = null)
    {
        _holdTime = holdTime;
        SpiritType = spiritType;
        CageId = cageId;
        Progress = new GoalProgress(initialValue, finishedValue, this);
    }

    public override bool CanGenerate(GoalGenerationContext context)
    {
        return context.CanHoldSpirits((int)Progress.FinishedValue, _holdTime, SpiritType, CageId);
    }

    public override bool TryReserveResources(GoalGenerationContext context)
    {
        return context.TryReserveHoldSpirits((int)Progress.FinishedValue, _holdTime, SpiritType, CageId);
    }

    public override bool ConflictsWith(IGoal other)
    {
        if (other is not HoldSpiritGoal holdGoal)
            return false;

        return FiltersConflict(SpiritType, holdGoal.SpiritType) &&
               FiltersConflict(CageId, holdGoal.CageId);
    }

    public void AddProgress(int spiritCount, float holdTime)
    {
        var holdPart = holdTime / _holdTime;
        var totalSpirits = EnergyVector.FloatToDecimal(holdPart) * spiritCount;

        Progress.Value += totalSpirits;
    }

    private string GetHoldText()
    {
        return SpiritType.HasValue
            ? $"Hold {Progress.FinishedValue:0.##} {SpiritType.Value} spirits for {_holdTime:0.#} seconds"
            : $"Hold {Progress.FinishedValue:0.##} spirits for {_holdTime:0.#} seconds";
    }

    private string GetCageText()
    {
        return CageId.HasValue ? " in a specific cage" : string.Empty;
    }

}
