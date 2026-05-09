using UnityEngine;

public sealed class InteractionCrosshairState : MonoBehaviour
{
    [SerializeField] private InteractionController _interactionController;
    [SerializeField] private LayerMask _interactableLayerMask;
    [SerializeField] private string _interactableCrosshairId = "interactable";

    private void Awake()
    {
        ResolveInteractionController();
    }

    private void LateUpdate()
    {
        ResolveInteractionController();

        if (_interactionController == null)
            return;

        var crosshair = PlayerCrosshairView.Instance;

        if (crosshair == null)
            return;

        if (IsHoveringInteractableLayer())
            crosshair.SetCrosshair(_interactableCrosshairId);
        else if (crosshair.CurrentId == _interactableCrosshairId)
            crosshair.ResetCrosshair();
    }

    private void ResolveInteractionController()
    {
        if (_interactionController == null)
            _interactionController = GetComponent<InteractionController>();

        if (_interactionController == null)
            _interactionController = GetComponentInParent<InteractionController>();
    }

    private bool IsHoveringInteractableLayer()
    {
        if (!_interactionController.HasHoverHit)
            return false;

        var layer = _interactionController.HoveredLayer;
        return layer >= 0 && (_interactableLayerMask.value & (1 << layer)) != 0;
    }
}
