using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionController : MonoBehaviour
{
    [SerializeField] private Transform _rayOrigin;
    [SerializeField] private float _rayDistance = 3f;
    [SerializeField] private LayerMask _interactionMask = Physics.DefaultRaycastLayers;

    private InputSystem_Actions _inputActions;
    private InputSystem_Actions.PlayerActions PlayerActions => _inputActions.Player;

    private void OnEnable()
    {
        _inputActions ??= new InputSystem_Actions();
        PlayerActions.Interact.started += TryInteractWithCtx;
        PlayerActions.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
            PlayerActions.Interact.started -= TryInteractWithCtx;
            PlayerActions.Disable();
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private void TryInteractWithCtx(InputAction.CallbackContext ctx)
    {
        TryInteract();
    }

    private void TryInteract()
    {
        var origin = _rayOrigin.position;
        var direction = _rayOrigin.forward;
        var hits = Physics.RaycastAll(
            origin,
            direction,
            Mathf.Max(0f, _rayDistance),
            _interactionMask,
            QueryTriggerInteraction.UseGlobal
        );

        Debug.DrawRay(origin, direction * _rayDistance, Color.red, 2f);
        
        if (hits.Length == 0)
            return;

        System.Array.Sort(hits, (first, second) => first.distance.CompareTo(second.distance));

        for (var i = 0; i < hits.Length; i++)
        {
            var interactable = hits[i].collider.GetComponentInParent<IInteractable>();

            if (interactable == null)
                interactable = hits[i].collider.GetComponentInChildren<IInteractable>();

            if (interactable == null)
                continue;

            Debug.Log("Interacting with " + interactable.GetType().Name);
            
            interactable.Interact();
            return;
        }
    }
}
