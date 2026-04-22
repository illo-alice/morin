using System.Collections.Generic;
using System.Linq;

public class GoalGenerationContext
{
    private readonly Dictionary<SpiritType, int> _availableSpiritsByType = new();
    private readonly Dictionary<EnergyType, float> _availableEnergyByType = new();

    private int _randomIndex;

    public IReadOnlyDictionary<SpiritType, int> AvailableSpiritsByType => _availableSpiritsByType;
    public IReadOnlyDictionary<EnergyType, float> AvailableEnergyByType => _availableEnergyByType;

    public int TotalAvailableSpirits => _availableSpiritsByType.Values.Sum();
    public float TotalAvailableEnergy => _availableEnergyByType.Values.Sum();

    public static GoalGenerationContext FromPreGeneratorData(PreGeneratorData data)
    {
        var context = new GoalGenerationContext();

        foreach (var spiritType in SpiritTypeEnum.Values)
            context._availableSpiritsByType[spiritType] = 0;

        foreach (var energyType in EnergyTypeEnum.Values)
            context._availableEnergyByType[energyType] = 0;

        if (data?.buildings == null)
            return context;

        foreach (var building in data.buildings)
        {
            if (building == null)
                continue;

            context._availableSpiritsByType[building.spiritType]++;
            context._availableEnergyByType[building.baseEnergyType] += building.energyCount;
        }

        return context;
    }

    public bool HasSpirits(int amount, SpiritType spiritType)
    {
        if (amount <= 0)
            return true;

        return _availableSpiritsByType[spiritType] >= amount;
    }

    public bool HasAnySpirits(int amount)
    {
        return amount <= 0 || TotalAvailableSpirits >= amount;
    }

    public bool HasEnergy(float amount, EnergyType energyType)
    {
        if (amount <= 0f)
            return true;

        return _availableEnergyByType[energyType] >= amount;
    }

    public bool HasAnyEnergy(float amount)
    {
        return amount <= 0f || TotalAvailableEnergy >= amount;
    }

    public int Range(int minInclusive, int maxExclusive, int salt)
    {
        return RandomUtil.Range(
            minInclusive,
            maxExclusive,
            WorldParameters.Seed,
            salt,
            _randomIndex++
        );
    }

    public float Range(float minInclusive, float maxInclusive, int salt)
    {
        if (maxInclusive <= minInclusive)
            return minInclusive;

        return minInclusive + Value01(salt) * (maxInclusive - minInclusive);
    }

    public float Value01(int salt)
    {
        return RandomUtil.Value01(
            WorldParameters.Seed,
            salt,
            _randomIndex++
        );
    }
}
