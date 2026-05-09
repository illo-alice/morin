using UnityEngine;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    [SerializeField] private LoadingScreenView _prefab;

    private LoadingScreenView _view;
    private IBootProgressSource _progressSource;
    private Coroutine _bindRoutine;

    private void Awake()
    {
        if (_prefab != null)
            _view = Instantiate(_prefab);
    }

    private void OnEnable()
    {
        _bindRoutine = StartCoroutine(BindWhenReady());
    }

    private void OnDisable()
    {
        if (_bindRoutine != null)
            StopCoroutine(_bindRoutine);

        Unbind();
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private IEnumerator BindWhenReady()
    {
        while (!G.TryGet<IBootProgressSource>(out _progressSource))
            yield return null;

        _progressSource.ProgressChanged += UpdateProgress;
        _progressSource.Finished += Hide;

        if (_progressSource.IsFinished)
            Hide();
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

    private void Unbind()
    {
        if (_progressSource == null)
            return;

        _progressSource.ProgressChanged -= UpdateProgress;
        _progressSource.Finished -= Hide;
        _progressSource = null;
    }
}
