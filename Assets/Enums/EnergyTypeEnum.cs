public enum EnergyType
{
    Vibe,
    Electric,
    Smile,
}

public static class EnergyTypeEnum
{
    public static readonly EnergyType[] Values = (EnergyType[])System.Enum.GetValues(typeof(EnergyType));
    public static int Count => Values.Length;

    public static EnergyType FromMobType(MobType mobType)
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

    public static EnergyType FromBiomeType(BiomeType biomeType)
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

    public static MobType ToMobType(EnergyType energyType)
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

    public static BiomeType ToBiomeType(EnergyType energyType)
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
}
