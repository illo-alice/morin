using UnityEngine;
using UnityEngine.Events;

public class Ingredient : MonoBehaviour, IHasItemData, IInteractable, IWorldObjectStateHandler
{
    [SerializeField] private IngredientDefinition _itemDefinition;
    
    private int _count = 1;
    
    public IItemData ItemData => _itemDefinition;
    public IngredientDefinition Definition => _itemDefinition;

    public void Interact()
    {
        if (InventoryManager.Instance.AddItem(_itemDefinition, _count, out var addedCount))
        {
            _count -= addedCount;

            if (_count <= 0)
            {
                var persistent = GetComponent<PersistentWorldObject>();

                if (persistent != null)
                    persistent.RemoveFromPersistence();

                Destroy(gameObject);
            }
        }
    }

    public bool TryCaptureState(out string stateJson)
    {
        stateJson = null;
        return false;
    }

    public void ApplyState(string stateJson)
    {
        
    }
}
