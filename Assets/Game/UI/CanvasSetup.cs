using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(GraphicRaycaster))]
public class CanvasSetup : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;

    private GraphicRaycaster _raycaster;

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

        // Регистрируем UI в InteractionController
        InteractionController.instance?.RegisterRaycaster(_raycaster);
    }

    private void OnDisable()
    {
        PlayerCamera.OnInstanceCreated.RemoveListener(Setup);

        // Отписываем при отключении
        InteractionController.instance?.UnregisterRaycaster(_raycaster);
    }

    private void OnDestroy()
    {
        // На всякий случай (если Disable не вызвался)
        InteractionController.instance?.UnregisterRaycaster(_raycaster);
    }

    private void Setup(PlayerCamera instance)
    {
        if (_canvas == null || instance == null)
            return;

        _canvas.worldCamera = instance.Value;
    }
}