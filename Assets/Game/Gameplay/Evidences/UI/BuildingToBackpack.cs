using UnityEngine;

public class BuildingToBackpack : MonoBehaviour
{
    [SerializeField] private Building _building;
    [SerializeField] private string _playerLayerName;
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;

        var backpack = other.gameObject.GetComponentInChildren<BackpackBuilding>(true);
        if (backpack == null)
            return;

        backpack.SetBuilding(_building);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;
        
        var backpack = other.gameObject.GetComponentInChildren<BackpackBuilding>(true);
        if (backpack == null)
            return;

        backpack.SetBuilding(null);
    }
}
