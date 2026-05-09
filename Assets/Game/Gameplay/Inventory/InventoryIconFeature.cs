using UnityEngine;

[CreateAssetMenu(fileName = "InventoryIcon", menuName = "Game Content/Features/Inventory/Icon")]
public class InventoryIconFeature : CMSFeature, IInventoryIconFeature
{
    [SerializeField] private Sprite _icon;

    public Sprite InventoryIcon => _icon;
}
