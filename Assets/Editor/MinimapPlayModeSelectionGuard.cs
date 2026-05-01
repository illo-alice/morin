using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MinimapPlayModeSelectionGuard
{
    static MinimapPlayModeSelectionGuard()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
            ClearMinimapIconLayerSelection();
    }

    private static void ClearMinimapIconLayerSelection()
    {
        var activeObject = Selection.activeObject;

        if (activeObject == null)
            return;

        if (activeObject is MinimapObjectIconLayer)
        {
            Selection.activeObject = null;
            return;
        }

        if (activeObject is GameObject gameObject && gameObject.GetComponent<MinimapObjectIconLayer>() != null)
            Selection.activeObject = null;
    }
}
