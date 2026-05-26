using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ButtonSoundFeedback : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private string _hoverSoundId;
    [SerializeField] private string _clickSoundId;
    [SerializeField, Min(0f)] private float _volumeMultiplier = 1f;

    private void OnValidate()
    {
        if (_button == null)
            _button = GetComponent<Button>();
    }

    private void Awake()
    {
        if (_button == null)
            _button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (_button != null)
            _button.onClick.AddListener(PlayClick);
    }

    private void OnDisable()
    {
        if (_button != null)
            _button.onClick.RemoveListener(PlayClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable)
            return;

        Play(_hoverSoundId);
    }

    private void PlayClick()
    {
        Play(_clickSoundId);
    }

    private void Play(string soundId)
    {
        if (string.IsNullOrWhiteSpace(soundId))
            return;

        SoundManager.Play(soundId, _volumeMultiplier);
    }
}
