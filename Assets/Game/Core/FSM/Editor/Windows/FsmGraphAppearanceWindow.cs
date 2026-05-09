#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class FsmGraphAppearanceWindow : EditorWindow
{
    private FsmGraphWindow _graphWindow;

    internal static void Open(FsmGraphWindow graphWindow)
    {
        var window = GetWindow<FsmGraphAppearanceWindow>(true, "FSM UI Settings");
        window.minSize = new Vector2(300f, 170f);
        window._graphWindow = graphWindow;
        window.ShowUtility();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Interface Colors", EditorStyles.boldLabel);
        EditorGUILayout.Space(6f);

        if (_graphWindow == null)
        {
            EditorGUILayout.HelpBox("Open this window from the FSM graph.", MessageType.Info);
            return;
        }

        EditorGUI.BeginChangeCheck();
        Color startColor = EditorGUILayout.ColorField("Start Node", _graphWindow.StartNodeColor);
        Color regularColor = EditorGUILayout.ColorField("Regular Node", _graphWindow.RegularNodeColor);
        Color selectedColor = EditorGUILayout.ColorField("Selected Glow", _graphWindow.SelectedNodeColor);
        if (EditorGUI.EndChangeCheck())
        {
            _graphWindow.StartNodeColor = startColor;
            _graphWindow.RegularNodeColor = regularColor;
            _graphWindow.SelectedNodeColor = selectedColor;
        }

        EditorGUILayout.Space(10f);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Reset", GUILayout.Width(100f)))
            _graphWindow.ResetEditorColors();
        GUILayout.EndHorizontal();
    }
}
#endif
