using UnityEngine;

public class Ingredient : MonoBehaviour, IHasItemData, IInteractable
{
    [SerializeField] private InventoryItemDefinition _itemDefinition;
    public IItemData ItemData => _itemDefinition;

    private int _count = 1;
    
    public void Interact()
    {
        if (InventoryManager.Instance.AddItem(_itemDefinition, _count, out var addedCount))
        {
            _count -= addedCount;

            if (_count <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
