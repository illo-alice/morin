using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class LoadingScreenPrefabBuilder
{
    private const string PrefabPath = "Assets/Game/UI/LoadingScreen.prefab";
    private const string ScenePath = "Assets/Game/Scenes/SampleScene.unity";

    [InitializeOnLoadMethod]
    private static void BuildIfMissing()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(PrefabPath))
                return;

            Build();
        };
    }

    [MenuItem("Morin/Build Loading Screen Prefab")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Game/UI");

        var prefabRoot = CreatePrefabRoot();
        var view = prefabRoot.GetComponent<LoadingScreenView>();
        var progressBar = CreateProgressBar(prefabRoot.transform);
        var progressText = CreateProgressText(prefabRoot.transform);

        SetSerializedField(view, "_progressBar", progressBar);
        SetSerializedField(view, "_progressText", progressText);

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        Object.DestroyImmediate(prefabRoot);

        var scene = EditorSceneManager.OpenScene(ScenePath);
        var loadingScreen = Object.FindFirstObjectByType<LoadingScreen>();
        var prefab = AssetDatabase.LoadAssetAtPath<LoadingScreenView>(PrefabPath);

        SetSerializedField(loadingScreen, "_prefab", prefab);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static GameObject CreatePrefabRoot()
    {
        var root = new GameObject(
            "LoadingScreen",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(LoadingScreenView)
        );

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var background = root.AddComponent<Image>();
        background.color = new Color(0.035f, 0.041f, 0.052f, 0.96f);

        Stretch(root.GetComponent<RectTransform>());
        CreateTitle(root.transform);

        return root;
    }

    private static void CreateTitle(Transform parent)
    {
        var titleObject = CreateRect("Title", parent);
        var titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.2f, 0.52f);
        titleRect.anchorMax = new Vector2(0.8f, 0.65f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        var title = titleObject.AddComponent<Text>();
        title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title.text = "Generating world";
        title.alignment = TextAnchor.MiddleCenter;
        title.fontSize = 42;
        title.color = new Color(0.92f, 0.88f, 0.78f, 1f);
    }

    private static Slider CreateProgressBar(Transform parent)
    {
        var sliderObject = CreateRect("Progress Slider", parent);
        var sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.25f, 0.43f);
        sliderRect.anchorMax = new Vector2(0.75f, 0.47f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        var background = sliderObject.AddComponent<Image>();
        background.color = new Color(0.12f, 0.14f, 0.16f, 1f);

        var fillArea = CreateRect("Fill Area", sliderObject.transform);
        Stretch(fillArea.GetComponent<RectTransform>());

        var fillObject = CreateRect("Fill", fillArea.transform);
        var fillRect = fillObject.GetComponent<RectTransform>();
        Stretch(fillRect);

        var fill = fillObject.AddComponent<Image>();
        fill.color = new Color(0.9f, 0.62f, 0.24f, 1f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;

        var slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.targetGraphic = background;
        slider.fillRect = fillRect;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        return slider;
    }

    private static Text CreateProgressText(Transform parent)
    {
        var textObject = CreateRect("Progress Text", parent);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.2f, 0.34f);
        textRect.anchorMax = new Vector2(0.8f, 0.41f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "Preparing...";
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 24;
        text.color = new Color(0.72f, 0.76f, 0.78f, 1f);

        return text;
    }

    private static GameObject CreateRect(string objectName, Transform parent)
    {
        var result = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static void SetSerializedField(Object target, string fieldName, Object value)
    {
        var serializedObject = new SerializedObject(target);
        serializedObject.FindProperty(fieldName).objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }
}
