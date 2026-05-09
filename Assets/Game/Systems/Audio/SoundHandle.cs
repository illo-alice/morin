using UnityEngine;

public readonly struct SoundHandle
{
    private readonly AudioSource _source;
    private readonly int _playId;

    public SoundHandle(AudioSource source, int playId)
    {
        _source = source;
        _playId = playId;
    }

    public bool IsValid => _source != null && _source.isPlaying && _source.GetInstanceID() == _playId;

    public void Stop()
    {
        if (_source == null)
            return;

        _source.Stop();
    }

    public void SetVolume(float volume)
    {
        if (_source == null)
            return;

        _source.volume = Mathf.Clamp01(volume);
    }
}
