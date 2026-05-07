using UnityEngine;

[DisallowMultipleComponent]
public class CameraFacingCanvas : MonoBehaviour
{
    [SerializeField] private Transform _targetCamera;
    [SerializeField] private bool _usePlayerCamera = true;
    [SerializeField] private bool _keepUpright = true;
    [SerializeField] private bool _faceAwayFromCamera = true;

    private void LateUpdate()
    {
        var cameraTransform = ResolveCameraTransform();

        if (cameraTransform == null)
            return;

        var direction = _faceAwayFromCamera
            ? transform.position - cameraTransform.position
            : cameraTransform.position - transform.position;

        if (_keepUpright)
            direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private Transform ResolveCameraTransform()
    {
        if (_targetCamera != null)
            return _targetCamera;

        if (_usePlayerCamera && PlayerCamera.instance != null && PlayerCamera.instance.Value != null)
            return PlayerCamera.instance.Value.transform;

        return Camera.main != null ? Camera.main.transform : null;
    }
}
