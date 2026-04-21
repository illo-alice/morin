public enum SpiritType
{
    Azure,
    Karo,
    Fairy,
    Filly,
    Roroon,
}

public static class SpiritTypeEnum
{
    public static readonly SpiritType[] Values = (SpiritType[])System.Enum.GetValues(typeof(SpiritType));
    public static int Count => Values.Length;
}
