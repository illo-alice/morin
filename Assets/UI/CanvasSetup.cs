using UnityEngine;

public class CanvasSetup : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;

    private void Awake()
    {
        if (PlayerCamera.instance != null)
        {
            Setup(PlayerCamera.instance);
        }
        else
        {
            PlayerCamera.OnInstanceCreated.AddListener(Setup);
        }
    }

    private void Setup(PlayerCamera instance)
    {
        _canvas.worldCamera = instance.Value;
    }
}
