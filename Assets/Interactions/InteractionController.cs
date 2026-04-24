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
        PlayerActions.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
            PlayerActions.Disable();
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private void Update()
    {
        if (!PlayerActions.Interact.WasPerformedThisFrame())
            return;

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

            interactable.Interact();
            return;
        }
    }
}
