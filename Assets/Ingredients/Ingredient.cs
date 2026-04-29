using UnityEngine;

public class Ingredient : MonoBehaviour, IHasItemData, IInteractable, IWorldObjectStateHandler
{
    [SerializeField] private IngredientFlaskHolder _flaskHolder;

    private IngredientData _itemData;
    
    private int _count = 1;
    
    public IItemData ItemData => _itemData;
    public IngredientData Data => _itemData;

    private void Reset()
    {
        _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    private void Awake()
    {
        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    public void Initialize(IngredientData data, int count = 1)
    {
        _itemData = data;
        _count = Mathf.Max(1, count);
    }

    public void Interact()
    {
        if (InventoryManager.Instance.AddItem(_itemData, _count, out var addedCount))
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
        if (_itemData == null)
        {
            stateJson = null;
            return false;
        }

        stateJson = JsonUtility.ToJson(new IngredientState
        {
            ingredientId = _itemData.Id,
            count = _count
        });
        return true;
    }

    public void ApplyState(string stateJson)
    {
        if (string.IsNullOrEmpty(stateJson))
            return;

        var state = JsonUtility.FromJson<IngredientState>(stateJson);

        if (!IngredientPool.TryGetIngredient(state.ingredientId, out var data))
            return;

        Initialize(data, state.count);

        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();

        if (_flaskHolder != null)
            _flaskHolder.ApplyVisual(data);
    }

    [System.Serializable]
    private struct IngredientState
    {
        public int ingredientId;
        public int count;
    }
}
