public enum BiomeType
{
    Purple,
    Yellow,
    Red,
}

public static class BiomeTypeEnum
{
    public static readonly BiomeType[] Values = (BiomeType[])System.Enum.GetValues(typeof(BiomeType));
    public static int Count => Values.Length;

    public static BiomeType FromMobType(MobType mobType)
    {
        switch (mobType)
        {
            case MobType.Nutcracker:
                return BiomeType.Purple;
            case MobType.RoboDog:
                return BiomeType.Yellow;
            case MobType.Clown:
                return BiomeType.Red;
            default:
                return BiomeType.Purple;
        }
    }

    public static BiomeType FromEnergyType(EnergyType energyType)
    {
        switch (energyType)
        {
            case EnergyType.Vibe:
                return BiomeType.Purple;
            case EnergyType.Electric:
                return BiomeType.Yellow;
            case EnergyType.Smile:
                return BiomeType.Red;
            default:
                return BiomeType.Purple;
        }
    }

    public static MobType ToMobType(BiomeType biomeType)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                return MobType.Nutcracker;
            case BiomeType.Yellow:
                return MobType.RoboDog;
            case BiomeType.Red:
                return MobType.Clown;
            default:
                return MobType.Nutcracker;
        }
    }

    public static EnergyType ToEnergyType(BiomeType biomeType)
    {
        switch (biomeType)
        {
            case BiomeType.Purple:
                return EnergyType.Vibe;
            case BiomeType.Yellow:
                return EnergyType.Electric;
            case BiomeType.Red:
                return EnergyType.Smile;
            default:
                return EnergyType.Vibe;
        }
    }
}
