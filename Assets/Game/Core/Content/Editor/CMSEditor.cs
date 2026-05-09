using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CMS))]
public class CMSEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();

        if (GUILayout.Button("Collect All Game Content"))
            CollectAllGameContent();
    }

    private void CollectAllGameContent()
    {
        var cms = (CMS)target;
        var content = new List<CMSContentDefinition>();
        var guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Game" });

        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);

            for (var assetIndex = 0; assetIndex < assets.Length; assetIndex++)
            {
                if (assets[assetIndex] is CMSContentDefinition definition && !content.Contains(definition))
                    content.Add(definition);
            }
        }

        content.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var serializedCMS = new SerializedObject(cms);
        var contentProperty = serializedCMS.FindProperty("_authoredContent");
        contentProperty.arraySize = content.Count;

        for (var i = 0; i < content.Count; i++)
            contentProperty.GetArrayElementAtIndex(i).objectReferenceValue = content[i];

        serializedCMS.ApplyModifiedProperties();
        EditorUtility.SetDirty(cms);
        AssetDatabase.SaveAssets();
    }
}
