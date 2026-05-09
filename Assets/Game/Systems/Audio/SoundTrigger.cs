using UnityEngine;

public class SoundTrigger : MonoBehaviour
{
    [SerializeField] private string _soundId;
    [SerializeField] private bool _playAtTransform = true;
    [SerializeField] private bool _useThisObjectAsNoiseSource = true;
    [SerializeField, Min(0f)] private float _volumeMultiplier = 1f;

    private SoundHandle _loopHandle;

    public void Play()
    {
        if (_playAtTransform)
        {
            _loopHandle = SoundManager.PlayAt(
                _soundId,
                transform.position,
                _useThisObjectAsNoiseSource ? gameObject : null,
                _volumeMultiplier
            );
            return;
        }

        _loopHandle = SoundManager.Play(_soundId, _volumeMultiplier);
    }

    public void Play(string soundId)
    {
        _soundId = soundId;
        Play();
    }

    public void Stop()
    {
        _loopHandle.Stop();
    }
}
