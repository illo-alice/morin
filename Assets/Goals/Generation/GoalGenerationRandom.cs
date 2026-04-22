using System.Collections.Generic;

public static class GoalGenerationRandom
{
    public static GoalDefinition GetWeightedRandomDefinition(
        IReadOnlyList<GoalDefinition> definitions,
        GoalGenerationContext context)
    {
        var totalWeight = 0;

        foreach (var definition in definitions)
        {
            if (definition == null)
                continue;

            totalWeight += definition.Weight;
        }

        if (totalWeight <= 0)
            return null;

        var randomWeight = context.Range(0, totalWeight, 101);

        foreach (var definition in definitions)
        {
            if (definition == null)
                continue;

            if (randomWeight < definition.Weight)
                return definition;

            randomWeight -= definition.Weight;
        }

        return null;
    }

    public static List<SpiritType> GetAvailableSpiritTypes(GoalGenerationContext context)
    {
        var result = new List<SpiritType>();

        foreach (var pair in context.AvailableSpiritsByType)
        {
            if (pair.Value > 0)
                result.Add(pair.Key);
        }

        return result;
    }

    public static List<EnergyType> GetAvailableEnergyTypes(GoalGenerationContext context)
    {
        var result = new List<EnergyType>();

        foreach (var pair in context.AvailableEnergyByType)
        {
            if (pair.Value > 0f)
                result.Add(pair.Key);
        }

        return result;
    }
}
