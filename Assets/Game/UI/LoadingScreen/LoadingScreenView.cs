using UnityEngine;
using UnityEngine.UI;

public class LoadingScreenView : MonoBehaviour
{
    [SerializeField] private Slider _progressBar;
    [SerializeField] private Text _progressText;

    public void SetProgress(BootProgress progress)
    {
        if (_progressBar != null)
            _progressBar.value = progress.Value;

        if (_progressText != null)
            _progressText.text = $"{GameLocalization.TranslateLoadingMessage(progress.Message)} {(progress.Value * 100f):0}%";
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
