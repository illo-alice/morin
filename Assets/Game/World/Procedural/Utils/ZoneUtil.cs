using UnityEngine;

public static class ZoneUtil
{
    public static Zone GetZoneByPoint(Vector2 point)
    {
        var centralPoint = WorldParameters.CentralPoint;
        var halfSize = WorldParameters.WorldSize / 2f;
        var zoneSize = halfSize / ZoneEnum.Count;
        var distance = Mathf.Max(Mathf.Abs(point.x - centralPoint.x), Mathf.Abs(point.y - centralPoint.y));

        var zoneIndex = Mathf.FloorToInt(distance / zoneSize);

        return zoneIndex < ZoneEnum.Count ? ZoneEnum.Values[zoneIndex] : Zone.Hard;
    }
}
