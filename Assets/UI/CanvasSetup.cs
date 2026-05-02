using UnityEngine;

public class CanvasSetup : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;

    private void Awake()
    {
        if (_canvas == null)
            _canvas = GetComponent<Canvas>();
    }

    private void OnEnable()
    {
        if (PlayerCamera.instance != null)
            Setup(PlayerCamera.instance);

        PlayerCamera.OnInstanceCreated.RemoveListener(Setup);
        PlayerCamera.OnInstanceCreated.AddListener(Setup);
    }

    private void OnDisable()
    {
        PlayerCamera.OnInstanceCreated.RemoveListener(Setup);
    }

    private void Setup(PlayerCamera instance)
    {
        if (_canvas == null || instance == null)
            return;

        _canvas.worldCamera = instance.Value;
    }
}
