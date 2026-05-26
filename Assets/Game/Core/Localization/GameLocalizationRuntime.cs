using TMPro;
using UnityEngine;

public sealed class GameLocalizationRuntime : MonoBehaviour
{
    private const float ScanIntervalSeconds = 0.35f;
    private float _nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var instance = new GameObject(nameof(GameLocalizationRuntime));
        DontDestroyOnLoad(instance);
        instance.AddComponent<GameLocalizationRuntime>();
        GameLocalization.ApplyToLoadedText();
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextScanTime)
            return;

        _nextScanTime = Time.unscaledTime + ScanIntervalSeconds;
        GameLocalization.ApplyToLoadedText();
    }
}
