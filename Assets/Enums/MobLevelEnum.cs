public enum MobLevel
{
    Weak,
    Normal,
    Strong,
}

public static class MobLevelEnum
{
    public static readonly MobLevel[] Values = (MobLevel[])System.Enum.GetValues(typeof(MobLevel));
    public static int Count => Values.Length;
}
