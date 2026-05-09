public static class StructureGoalCostResolver
{
    public static EnergyVector GetCostPerUnit<TFeature>(StructureData structure) where TFeature : ICMSFeature
    {
        var structureId = structure != null ? structure.stableId : -1;

        if (typeof(TFeature) == typeof(FurnaceFeature))
            return StructureEnergyCostUtil.GetFurnaceEnergyCostPerSpirit(structureId);

        if (typeof(TFeature) == typeof(CageFeature))
            return StructureEnergyCostUtil.GetCageEnergyCostPerSpiritSecond(structureId);

        return default;
    }
}
