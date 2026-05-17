using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(GraphicRaycaster))]
public class CanvasSetup : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;

    private GraphicRaycaster _raycaster;
    private Coroutine _registerRoutine;
    private bool _registered;

    private void Awake()
    {
        if (_canvas == null)
            _canvas = GetComponent<Canvas>();

        _raycaster = GetComponent<GraphicRaycaster>();
    }

    private void OnEnable()
    {
        if (PlayerCamera.instance != null)
            Setup(PlayerCamera.instance);

        PlayerCamera.OnInstanceCreated.RemoveListener(Setup);
        PlayerCamera.OnInstanceCreated.AddListener(Setup);

        TryRegisterRaycaster();

        if (!_registered)
            _registerRoutine = StartCoroutine(RegisterWhenInteractionControllerReady());
    }

    private void OnDisable()
    {
        PlayerCamera.OnInstanceCreated.RemoveListener(Setup);

        if (_registerRoutine != null)
        {
            StopCoroutine(_registerRoutine);
            _registerRoutine = null;
        }

        UnregisterRaycaster();
    }

    private void OnDestroy()
    {
        UnregisterRaycaster();
    }

    private void Setup(PlayerCamera instance)
    {
        if (_canvas == null || instance == null)
            return;

        _canvas.worldCamera = instance.Value;
        TryRegisterRaycaster();
    }

    private IEnumerator RegisterWhenInteractionControllerReady()
    {
        while (!_registered && isActiveAndEnabled)
        {
            TryRegisterRaycaster();
            yield return null;
        }

        _registerRoutine = null;
    }

    private void TryRegisterRaycaster()
    {
        if (_registered || _raycaster == null)
            return;

        var interactionController = InteractionController.instance;

        if (interactionController == null)
            return;

        interactionController.RegisterRaycaster(_raycaster);
        _registered = true;
    }

    private void UnregisterRaycaster()
    {
        if (!_registered)
            return;

        InteractionController.instance?.UnregisterRaycaster(_raycaster);
        _registered = false;
    }
}
