using UnityEngine;

[CreateAssetMenu(fileName = "ItemStack", menuName = "Game Content/Features/Inventory/Item Stack")]
public class ItemStackFeature : CMSFeature, IItemStackFeature
{
    [SerializeField, Min(1)] private int maxCountInSlot = 1;

    public int MaxCountInSlot => Mathf.Max(1, maxCountInSlot);
}
