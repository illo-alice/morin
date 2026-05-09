using UnityEngine;

public class Ingredient : MonoBehaviour, IHasItemContent, IInteractable, IWorldObjectStateHandler
{
    [SerializeField] private IngredientFlaskHolder _flaskHolder;

    private CMSContent _content;
    
    private int _count = 1;
    
    public CMSContent ItemContent => _content;
    public IngredientData Data => _content != null ? _content.Get<IngredientData>() : null;

    private void Reset()
    {
        _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    private void Awake()
    {
        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    public void Initialize(CMSContent content, int count = 1)
    {
        _content = content;
        _count = Mathf.Max(1, count);
    }

    public void Interact()
    {
        if (InventoryManager.Instance.AddItem(_content, _count, out var addedCount))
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
        if (_content == null)
        {
            stateJson = null;
            return false;
        }

        stateJson = JsonUtility.ToJson(new IngredientState
        {
            ingredientId = _content.Id,
            count = _count
        });
        return true;
    }

    public void ApplyState(string stateJson)
    {
        if (string.IsNullOrEmpty(stateJson))
            return;

        var state = JsonUtility.FromJson<IngredientState>(stateJson);

        if (!IngredientContent.TryGet(state.ingredientId, out var content, out var data))
            return;

        Initialize(content, state.count);

        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();

        if (_flaskHolder != null)
            _flaskHolder.ApplyVisual(data);
    }

    [System.Serializable]
    private struct IngredientState
    {
        public string ingredientId;
        public int count;
    }
}
