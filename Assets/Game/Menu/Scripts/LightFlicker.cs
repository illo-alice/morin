using System;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

public class LightFlicker : MonoBehaviour
{
    [SerializeField] private Light _light;

    [SerializeField] private float _minIntensity = 2f;
    [SerializeField] private float _maxIntensity = 17f;

    [SerializeField] private float _minDuration = 0.05f;
    [SerializeField] private float _maxDuration = 0.3f;

    private float _originalIntensity;
    private Sequence _sequence;
    
    private void Start()
    {
        _originalIntensity = _light.intensity;

        StartFlicker();
    }

    private void StartFlicker()
    {
        float target =
            Random.Range(_minIntensity, _maxIntensity);

        float duration =
            Random.Range(_minDuration, _maxDuration);

        _sequence = DOTween.Sequence()
            .Append(
                _light.DOIntensity(
                    target,
                    duration))
            .Append(
                _light.DOIntensity(
                    _originalIntensity,
                    duration))
            .OnComplete(StartFlicker);
    }

    private void OnDestroy()
    {
        _sequence?.Kill();
    }
}