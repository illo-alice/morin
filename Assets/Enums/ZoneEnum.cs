public enum Zone
{
    Easy,
    Normal,
    Hard,
}

public static class ZoneEnum
{
    public static readonly Zone[] Values = (Zone[])System.Enum.GetValues(typeof(Zone));
    public static int Count => Values.Length;
}
