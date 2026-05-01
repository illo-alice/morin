using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DG.Tweening;

public class CorrectPicker : MonoBehaviour
{
    [SerializeField] private EnergyTube _energyTube;
    [SerializeField] private Sprite _correctSprite;
    [SerializeField] private Sprite _incorrectSprite;
    [SerializeField] private Sprite _defaultSprite;

    [SerializeField] private Image _image;
    
    public readonly UnityEvent<Status> OnStatusChange = new();

    private void Awake()
    {
        _energyTube.OnIngredientLoaded.AddListener(OnIngredientLoaded);
    }

    private void OnIngredientLoaded(bool isLoaded)
    {
        var sequence = DOTween.Sequence();

        sequence.AppendCallback(() =>
        {
            if (isLoaded)
            {
                SetStatus(Status.Correct);
            }
            else
            {
                SetStatus(Status.Incorrect);
            }
        });

        sequence.AppendInterval(1f);
        
        sequence.AppendCallback(() => SetStatus(Status.Default));
    }
    
    public void SetStatus(Status status = Status.Default)
    {
        var sprite = status switch
        {
            Status.Default => _defaultSprite,
            Status.Correct => _correctSprite,
            Status.Incorrect => _incorrectSprite,
            _ => null
        };
        
        _image.sprite = sprite;
    }
    
    public enum Status
    {
        Default,
        Correct,
        Incorrect,
    }
}
