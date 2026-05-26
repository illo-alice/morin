using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MessageBox : MonoBehaviour, IMessageBox
{
    private const float DefaultDisableableAlpha = 30f / 255f;

    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private GameObject _disableable;
    [SerializeField] private Image _disableableImage;
    [SerializeField] private RectTransform _animatePanel;
    [SerializeField] private Button _ok;
    [SerializeField] private Button _cancel;
    [SerializeField, Range(0f, 1f)] private float _disableableTargetAlpha = DefaultDisableableAlpha;
    [SerializeField, Min(0f)] private float _animationDuration = 0.2f;
    [SerializeField] private Ease _showEase = Ease.OutBack;
    [SerializeField] private Ease _hideEase = Ease.InBack;

    private UniTaskCompletionSource<Answer> _tcs;
    private Tween _animation;
    private UnityAction _okAction;
    private UnityAction _cancelAction;
    
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        G.Register<IMessageBox>(this);

        SetDisableableAlpha(0f);

        if (_disableable != null)
            _disableable.SetActive(false);
    }

    private void OnDestroy()
    {
        _animation?.Kill();
        G.Unregister<IMessageBox>(this);
    }

    public UniTask<Answer> Show(string text)
    {
        ClearButtonListeners();

        _disableable.SetActive(true);

        GameLocalization.SetText(_text, text);
        
        _tcs = new UniTaskCompletionSource<Answer>();
        
        _okAction = () => Complete(Answer.Ok);
        _cancelAction = () => Complete(Answer.Cancel);
        
        _ok.onClick.AddListener(_okAction);
        _cancel.onClick.AddListener(_cancelAction);

        PlayShowAnimation();
        
        return _tcs.Task;
    }

    private void Complete(Answer answer)
    {
        if (_tcs == null)
            return;

        _tcs.TrySetResult(answer);
        _tcs = null;
        ClearButtonListeners();
        PlayHideAnimation();
    }

    private void PlayShowAnimation()
    {
        if (_animatePanel == null)
            return;

        _animation?.Kill();
        SetDisableableAlpha(0f);

        var sequence = DOTween.Sequence();

        if (_animatePanel != null)
        {
            _animatePanel.localScale = Vector3.zero;
            sequence.Join(_animatePanel
            .DOScale(Vector3.one, _animationDuration)
            .SetEase(_showEase));
        }

        if (_disableableImage != null)
            sequence.Join(_disableableImage.DOFade(_disableableTargetAlpha, _animationDuration));

        _animation = sequence;
    }

    private void PlayHideAnimation()
    {
        _animation?.Kill();

        var sequence = DOTween.Sequence();

        if (_animatePanel != null)
        {
            sequence.Join(_animatePanel
                .DOScale(Vector3.zero, _animationDuration)
                .SetEase(_hideEase));
        }

        if (_disableableImage != null)
            sequence.Join(_disableableImage.DOFade(0f, _animationDuration));

        _animation = sequence
            .OnComplete(HideImmediately);
    }

    private void HideImmediately()
    {
        if (_disableable != null)
            _disableable.SetActive(false);

        if (_animatePanel != null)
            _animatePanel.localScale = Vector3.one;

        SetDisableableAlpha(0f);
    }

    private void SetDisableableAlpha(float alpha)
    {
        if (_disableableImage == null)
            return;

        var color = _disableableImage.color;
        color.a = alpha;
        _disableableImage.color = color;
    }

    private void ClearButtonListeners()
    {
        if (_okAction != null && _ok != null)
            _ok.onClick.RemoveListener(_okAction);

        if (_cancelAction != null && _cancel != null)
            _cancel.onClick.RemoveListener(_cancelAction);

        _okAction = null;
        _cancelAction = null;
    }
    
    public enum Answer
    {
        Ok,
        Cancel
    }
}

public interface IMessageBox
{
    UniTask<MessageBox.Answer> Show(string text);
}
