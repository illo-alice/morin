using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class SoundVolumeSlider : MonoBehaviour
{
    [SerializeField] private SoundCategory _category = SoundCategory.Master;

    private Slider _slider;

    private void Awake()
    {
        _slider = GetComponent<Slider>();
        _slider.minValue = 0f;
        _slider.maxValue = 1f;
        _slider.SetValueWithoutNotify(SoundManager.GetVolume(_category));
    }

    private void OnEnable()
    {
        _slider ??= GetComponent<Slider>();
        _slider.onValueChanged.AddListener(SetVolume);
        _slider.SetValueWithoutNotify(SoundManager.GetVolume(_category));
    }

    private void OnDisable()
    {
        if (_slider != null)
            _slider.onValueChanged.RemoveListener(SetVolume);
    }

    private void SetVolume(float volume)
    {
        SoundManager.SetVolume(_category, volume);
    }
}
