#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

internal static class FsmGraphAppearanceSettings
{
    private const string Prefix = "MorinVille.FSM.Graph.";

    internal static Color GetColor(string key, Color fallback)
    {
        return new Color(
            EditorPrefs.GetFloat(Prefix + key + ".r", fallback.r),
            EditorPrefs.GetFloat(Prefix + key + ".g", fallback.g),
            EditorPrefs.GetFloat(Prefix + key + ".b", fallback.b),
            EditorPrefs.GetFloat(Prefix + key + ".a", fallback.a));
    }

    internal static void SetColor(string key, Color value)
    {
        EditorPrefs.SetFloat(Prefix + key + ".r", value.r);
        EditorPrefs.SetFloat(Prefix + key + ".g", value.g);
        EditorPrefs.SetFloat(Prefix + key + ".b", value.b);
        EditorPrefs.SetFloat(Prefix + key + ".a", value.a);
    }
}
#endif
