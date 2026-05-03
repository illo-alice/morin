#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MonoBehaviour), true)]
[CanEditMultipleObjects]
public class InspectorButtonEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        DrawButtons(target);
    }

    private void DrawButtons(Object targetObject)
    {
        var methods = targetObject
            .GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(m => m.GetCustomAttribute<InspectorButtonAttribute>() != null)
            .Where(m => m.GetParameters().Length == 0);

        foreach (var method in methods)
        {
            var attribute = method.GetCustomAttribute<InspectorButtonAttribute>();
            string buttonLabel = string.IsNullOrWhiteSpace(attribute.Label)
                ? ObjectNames.NicifyVariableName(method.Name)
                : attribute.Label;

            if (GUILayout.Button(buttonLabel))
            {
                foreach (var obj in targets)
                {
                    method.Invoke(obj, null);

                    if (!Application.isPlaying)
                        EditorUtility.SetDirty(obj);
                }
            }
        }
    }
}
#endif