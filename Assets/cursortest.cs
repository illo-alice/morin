using UnityEngine;
using UnityEngine.InputSystem;

public class cursortest : MonoBehaviour
{
    private InputSystem_Actions _inputActions;

    private void OnEnable()
    {
        _inputActions ??= new InputSystem_Actions();
        _inputActions.UI.Click.performed += OnClick;
        _inputActions.UI.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions == null)
            return;

        _inputActions.UI.Click.performed -= OnClick;
        _inputActions.UI.Disable();
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
        _inputActions = null;
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
