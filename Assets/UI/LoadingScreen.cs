using UnityEngine;
using UnityEngine.UI;
#if TMP_PRESENT
using TMPro;
#endif

public class LoadingScreen : MonoBehaviour
{
    [SerializeField] private Boot _boot;
    [SerializeField] private LoadingScreenView _prefab;

    private LoadingScreenView _view;

    private void Awake()
    {
        if (_prefab != null)
            _view = Instantiate(_prefab);

        if (_boot == null)
            _boot = FindFirstObjectByType<Boot>();

        if (_boot == null)
            return;

        _boot.OnProgressChanged.AddListener(UpdateProgress);
        _boot.OnBootFinished.AddListener(Hide);
    }

    private void OnDestroy()
    {
        if (_boot == null)
            return;

        _boot.OnProgressChanged.RemoveListener(UpdateProgress);
        _boot.OnBootFinished.RemoveListener(Hide);
    }

    private void UpdateProgress(BootProgress progress)
    {
        if (_view != null)
            _view.SetProgress(progress);
    }

    private void Hide()
    {
        if (_view != null)
            _view.Hide();
    }
}
