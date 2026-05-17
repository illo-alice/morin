using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class TextEffect : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private float _duration = 1f;

    private Tween tween;
    
    private void Start()
    {
        tween = _text
            .DOFade(0f, _duration)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDisable()
    {
        tween?.Kill();
    }
}