using UnityEngine;

public class LookToCursor : MonoBehaviour
{
    [SerializeField] private float _speed = 10f;
    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _target;
    [SerializeField] private Vector2 _maxAngles = new(25f, 15f);
    [SerializeField] private bool _invertVertical = true;

    private InputSystem_Actions _actions;
    private Quaternion _startLocalRotation;
    private Vector3 _startLocalEuler;

    private void Awake()
    {
        _actions ??= new InputSystem_Actions();
        CacheStartRotation();
    }

    private void OnEnable()
    {
        _actions ??= new InputSystem_Actions();
        CacheStartRotation();
        _actions.UI.Enable();
    }

    private void OnDisable()
    {
        _actions?.UI.Disable();
    }

    private void OnDestroy()
    {
        _actions?.Disable();
        _actions?.Dispose();
        _actions = null;
    }

    private void LateUpdate()
    {
        if (_camera == null || _target == null)
            return;

        Vector2 mouse = _actions.UI.Point.ReadValue<Vector2>();
        Vector3 viewportPoint = _camera.ScreenToViewportPoint(mouse);

        float yaw = Mathf.Clamp((viewportPoint.x - 0.5f) * 2f, -1f, 1f) * _maxAngles.x;
        float pitch = Mathf.Clamp((viewportPoint.y - 0.5f) * 2f, -1f, 1f) * _maxAngles.y;

        if (_invertVertical)
            pitch = -pitch;

        Quaternion targetRotation = Quaternion.Euler(
            _startLocalEuler.x,
            _startLocalEuler.y - yaw,
            _startLocalEuler.z + pitch
        );

        _target.localRotation = Quaternion.Lerp(
            _target.localRotation,
            targetRotation,
            Time.deltaTime * _speed
        );
    }

    private void CacheStartRotation()
    {
        if (_target != null)
        {
            _startLocalRotation = _target.localRotation;
            _startLocalEuler = _target.localEulerAngles;
        }
    }
}
