using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InteractionController : MonoBehaviour
{
    [SerializeField] private Transform _rayOrigin;
    [SerializeField] private float _rayDistance = 3f;
    [SerializeField] private LayerMask _interactionMask = Physics.DefaultRaycastLayers;

    private InputSystem_Actions _inputActions;

    private readonly List<GraphicRaycaster> _uiRaycasters = new();
    private readonly List<RaycastResult> _uiResults = new();
    private readonly RaycastHit[] _hoverHits = new RaycastHit[32];

    private InputSystem_Actions.PlayerActions PlayerActions => _inputActions.Player;

    public bool HasHoverHit { get; private set; }
    public RaycastHit HoverHit { get; private set; }
    public GameObject HoveredObject { get; private set; }
    public IInteractable HoveredInteractable { get; private set; }
    public int HoveredLayer => HoveredObject != null ? HoveredObject.layer : -1;

    public static InteractionController instance => G.TryGet<InteractionController>(out var instance) ? instance : null;

    private void Awake()
    {
        G.Register(this);
    }

    private void Update()
    {
        RefreshHoverStatus();
    }

    private void OnEnable()
    {
        _inputActions ??= new InputSystem_Actions();

        PlayerActions.Interact.started += TryInteractWithCtx;
        PlayerActions.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions == null)
            return;

        PlayerActions.Interact.started -= TryInteractWithCtx;
        PlayerActions.Disable();
    }

    private void OnDestroy()
    {
        G.Unregister(this);

        _inputActions?.Disable();
        _inputActions?.Dispose();
        _inputActions = null;

        _uiRaycasters.Clear();
    }

    public void RegisterRaycaster(GraphicRaycaster raycaster)
    {
        if (raycaster == null)
            return;

        if (!_uiRaycasters.Contains(raycaster))
            _uiRaycasters.Add(raycaster);
    }

    public void UnregisterRaycaster(GraphicRaycaster raycaster)
    {
        if (raycaster == null)
            return;

        _uiRaycasters.Remove(raycaster);
    }

    private void TryInteractWithCtx(InputAction.CallbackContext ctx)
    {
        TryInteract();
    }

    private void TryInteract()
    {
        RefreshHoverStatus();

        if (ShouldPrioritizeWorldInteract() && TryInteractWithWorld())
            return;

        if (TryInteractWithUi())
            return;

        TryInteractWithWorld();
    }

    private bool TryInteractWithWorld()
    {
        if (HoveredInteractable == null)
            return false;

        Debug.Log("Interacting with " + HoveredInteractable.GetType().Name);
        HoveredInteractable.Interact();
        return true;
    }

    private static bool ShouldPrioritizeWorldInteract()
    {
        var activityManager = PlayerActivityManager.Current;
        return activityManager == null || !activityManager.HasActiveActivity;
    }

    public void RefreshHoverStatus()
    {
        HasHoverHit = false;
        HoverHit = default;
        HoveredObject = null;
        HoveredInteractable = null;

        if (_rayOrigin == null)
            return;

        var origin = _rayOrigin.position;
        var direction = _rayOrigin.forward;

        var hitCount = Physics.RaycastNonAlloc(
            origin,
            direction,
            _hoverHits,
            Mathf.Max(0f, _rayDistance),
            _interactionMask,
            QueryTriggerInteraction.UseGlobal
        );

        Debug.DrawRay(origin, direction * _rayDistance, Color.red);

        if (hitCount <= 0)
            return;

        System.Array.Sort(_hoverHits, 0, hitCount, RaycastHitDistanceComparer.Instance);

        HoverHit = _hoverHits[0];
        HoveredObject = HoverHit.collider != null ? HoverHit.collider.gameObject : null;
        HasHoverHit = HoveredObject != null;

        for (var i = 0; i < hitCount; i++)
        {
            var hitCollider = _hoverHits[i].collider;

            if (hitCollider == null)
                continue;

            var interactable = hitCollider.GetComponentInParent<IInteractable>();

            if (interactable == null)
                interactable = hitCollider.GetComponentInChildren<IInteractable>();

            if (interactable == null)
                continue;

            HoveredInteractable = interactable;
            return;
        }
    }

    private bool TryInteractWithUi()
    {
        if (EventSystem.current == null)
            return false;

        RemoveInvalidRaycasters();

        if (_uiRaycasters.Count == 0)
            return false;

        var screenPoint = GetUiScreenPoint();

        var eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPoint,
            pressPosition = screenPoint,
            button = PointerEventData.InputButton.Left
        };

        _uiResults.Clear();

        for (var i = 0; i < _uiRaycasters.Count; i++)
        {
            var raycaster = _uiRaycasters[i];

            if (raycaster == null || !raycaster.isActiveAndEnabled)
                continue;

            raycaster.Raycast(eventData, _uiResults);
        }

        if (_uiResults.Count == 0)
            return false;

        _uiResults.Sort((first, second) => first.distance.CompareTo(second.distance));

        for (var i = 0; i < _uiResults.Count; i++)
        {
            var target = _uiResults[i].gameObject;
            var selectable = target.GetComponentInParent<Selectable>();

            if (selectable != null && (!selectable.IsActive() || !selectable.interactable))
                continue;

            var handled = ExecuteEvents.ExecuteHierarchy(
                target,
                eventData,
                ExecuteEvents.pointerClickHandler
            );

            if (!handled)
                continue;

            if (selectable != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject, eventData);

            return true;
        }

        return false;
    }

    private void RemoveInvalidRaycasters()
    {
        for (var i = _uiRaycasters.Count - 1; i >= 0; i--)
        {
            if (_uiRaycasters[i] == null)
                _uiRaycasters.RemoveAt(i);
        }
    }

    private static Vector2 GetUiScreenPoint()
    {
        return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new();

        public int Compare(RaycastHit first, RaycastHit second)
        {
            return first.distance.CompareTo(second.distance);
        }
    }
}
