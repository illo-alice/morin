using UnityEngine;
using UnityEngine.Events;

public class BackpackBuilding : MonoBehaviour
{
    private Building _building;

    public Building Building => _building;

    public readonly UnityEvent<Building> OnBuildingChanged = new();
    
    public void SetBuilding(Building building)
    {
        _building = building;
        OnBuildingChanged.Invoke(building);
    }
}
