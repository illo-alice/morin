public enum MobType
{
    Nutcracker,
    RoboDog,
    Clown,
}

public static class MobTypeEnum
{
    public static readonly MobType[] Values = (MobType[])System.Enum.GetValues(typeof(MobType));
    public static int Count => Values.Length;

    public static MobType FromEnergyType(EnergyType energyType)
    {
        switch (energyType)
        {
            case EnergyType.Vibe:
                return MobType.Nutcracker;
            case EnergyType.Electric:
                return MobType.RoboDog;
            case EnergyType.Smile:
                return MobType.Clown;
            default:
                return MobType.Nutcracker;
        }
    }

    public static MobType FromBiomeType(BiomeType biomeType)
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

    public static EnergyType ToEnergyType(MobType mobType)
    {
        switch (mobType)
        {
            case MobType.Nutcracker:
                return EnergyType.Vibe;
            case MobType.RoboDog:
                return EnergyType.Electric;
            case MobType.Clown:
                return EnergyType.Smile;
            default:
                return EnergyType.Vibe;
        }
    }

    public static BiomeType ToBiomeType(MobType mobType)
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
}
