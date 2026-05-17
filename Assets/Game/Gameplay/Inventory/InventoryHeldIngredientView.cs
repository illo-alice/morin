using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.Serialization;

public class InventoryHeldIngredientView : MonoBehaviour
{
    public static InventoryHeldIngredientView Instance => G.TryGet<InventoryHeldIngredientView>(out var instance) ? instance : null;

    [SerializeField] private Transform _holdPosition;
    [SerializeField] private bool _followHoldPosition = true;
    [SerializeField] private bool _ignoreParentScale = true;
    [SerializeField] private int _viewLayer = -1;
    [FormerlySerializedAs("_ingredientHoldRigs")]
    [SerializeField] private TwoBoneIKConstraint[] _ingredientHoldConstraints;
    [SerializeField, Range(0f, 1f)] private float _ingredientHoldWeight = 1f;
    [SerializeField, Min(0f)] private float _weightBlendSpeed = 8f;

    private InventoryManager _inventoryManager;
    private GameObject _currentView;
    private string _currentIngredientId;
    private float _targetConstraintWeight;

    public GameObject CurrentView => _currentView;
    public string CurrentIngredientId => _currentIngredientId;

    private void Awake()
    {
        if (G.TryGet<InventoryHeldIngredientView>(out var instance) && instance != this)
            return;

        G.Register(this);
    }

    private void OnEnable()
    {
        TryBindInventory();
        RefreshFromInventory();
    }

    private void Start()
    {
        TryBindInventory();
        RefreshFromInventory();
    }

    private void LateUpdate()
    {
        if (_followHoldPosition && _currentView != null)
            ApplyHoldTransform(_currentView.transform);

        UpdateConstraintWeights();
    }

    private void OnDisable()
    {
        UnbindInventory();
        ClearView();
    }

    private void OnDestroy()
    {
        G.Unregister(this);

        UnbindInventory();
        ClearView();
    }

    private void TryBindInventory()
    {
        if (_inventoryManager != null)
            return;

        _inventoryManager = InventoryManager.Instance;

        if (_inventoryManager == null)
            _inventoryManager = FindFirstObjectByType<InventoryManager>();

        if (_inventoryManager == null)
            return;

        _inventoryManager.SelectedItemChanged -= OnSelectedItemChanged;
        _inventoryManager.SelectedItemChanged += OnSelectedItemChanged;
    }

    private void UnbindInventory()
    {
        if (_inventoryManager == null)
            return;

        _inventoryManager.SelectedItemChanged -= OnSelectedItemChanged;
        _inventoryManager = null;
    }

    public void RefreshFromInventory()
    {
        if (_inventoryManager == null)
            return;

        OnSelectedItemChanged(_inventoryManager.SelectedItemContent);
    }

    public bool TryDetachCurrentIngredientView(
        CMSContent ingredient,
        Transform newParent,
        out GameObject view,
        bool worldPositionStays = false)
    {
        view = null;

        if (ingredient == null || _currentView == null || _currentIngredientId != ingredient.Id)
            return false;

        view = _currentView;
        _currentView = null;
        _currentIngredientId = null;

        if (newParent != null)
        {
            view.transform.SetParent(newParent, worldPositionStays);
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one;
        }

        return true;
    }

    private void OnSelectedItemChanged(CMSContent itemContent)
    {
        if (itemContent == null || !itemContent.Has<IngredientData>())
        {
            _targetConstraintWeight = 0f;
            ClearView();
            return;
        }

        _targetConstraintWeight = _ingredientHoldWeight;
        ShowIngredient(itemContent);
    }

    private void ShowIngredient(CMSContent ingredient)
    {
        if (ingredient == null || !ingredient.TryGet<IngredientData>(out var ingredientData) || _holdPosition == null)
        {
            ClearView();
            return;
        }

        if (_currentView != null && _currentIngredientId == ingredient.Id)
        {
            ApplyHoldTransform(_currentView.transform);
            return;
        }

        ClearView();

        var prefab = IngredientContent.GetFlaskPrefabByIndex(ingredientData.FlaskPrefabIndex);

        if (prefab == null)
            return;

        _currentView = Instantiate(prefab.gameObject, _holdPosition);
        _currentView.name = $"{prefab.name} Held View";
        _currentIngredientId = ingredient.Id;

        var holder = _currentView.GetComponent<IngredientFlaskHolder>();

        if (holder == null)
            holder = _currentView.GetComponentInChildren<IngredientFlaskHolder>(true);

        if (holder != null)
            holder.Initialize(ingredient);

        PrepareAsViewOnly(_currentView);
        ApplyHoldTransform(_currentView.transform);
    }

    private void ClearView()
    {
        _currentIngredientId = null;

        if (_currentView == null)
            return;

        Destroy(_currentView);
        _currentView = null;
    }

    private void UpdateConstraintWeights()
    {
        if (_ingredientHoldConstraints == null)
            return;

        var blendSpeed = Mathf.Max(0f, _weightBlendSpeed);

        for (var i = 0; i < _ingredientHoldConstraints.Length; i++)
        {
            var constraint = _ingredientHoldConstraints[i];

            if (constraint == null)
                continue;

            constraint.weight = blendSpeed <= 0f
                ? _targetConstraintWeight
                : Mathf.MoveTowards(constraint.weight, _targetConstraintWeight, blendSpeed * Time.deltaTime);
        }
    }

    private void ApplyHoldTransform(Transform target)
    {
        if (target == null || _holdPosition == null)
            return;

        if (target.parent != _holdPosition)
            target.SetParent(_holdPosition, false);

        target.localPosition = Vector3.zero;
        target.localRotation = Quaternion.identity;
        target.localScale = _ignoreParentScale
            ? GetLocalScaleForWorldScale(_holdPosition, _holdPosition.localScale)
            : Vector3.one;
    }

    private static Vector3 GetLocalScaleForWorldScale(Transform parent, Vector3 targetWorldScale)
    {
        if (parent == null)
            return targetWorldScale;

        var parentScale = parent.lossyScale;

        return new Vector3(
            DivideScale(targetWorldScale.x, parentScale.x),
            DivideScale(targetWorldScale.y, parentScale.y),
            DivideScale(targetWorldScale.z, parentScale.z)
        );
    }

    private static float DivideScale(float targetScale, float parentScale)
    {
        return Mathf.Abs(parentScale) <= 0.0001f ? targetScale : targetScale / parentScale;
    }

    private void PrepareAsViewOnly(GameObject root)
    {
        if (root == null)
            return;

        DisableColliders(root);
        DisableRigidbodies(root);
        DisableGameplayBehaviours(root);

        if (_viewLayer >= 0)
            SetLayerRecursively(root, _viewLayer);
    }

    private static void DisableColliders(GameObject root)
    {
        var colliders = root.GetComponentsInChildren<Collider>(true);

        for (var i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;
    }

    private static void DisableRigidbodies(GameObject root)
    {
        var rigidbodies = root.GetComponentsInChildren<Rigidbody>(true);

        for (var i = 0; i < rigidbodies.Length; i++)
        {
            rigidbodies[i].isKinematic = true;
            rigidbodies[i].useGravity = false;
            rigidbodies[i].detectCollisions = false;
        }
    }

    private static void DisableGameplayBehaviours(GameObject root)
    {
        var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);

        for (var i = 0; i < behaviours.Length; i++)
        {
            var behaviour = behaviours[i];

            if (behaviour == null || IsVisualBehaviour(behaviour))
                continue;

            behaviour.enabled = false;
        }
    }

    private static bool IsVisualBehaviour(MonoBehaviour behaviour)
    {
        return behaviour is IngredientFlaskHolder ||
               behaviour.GetType().Name == "LiquidVolume";
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;

        for (var i = 0; i < root.transform.childCount; i++)
            SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
    }
}
