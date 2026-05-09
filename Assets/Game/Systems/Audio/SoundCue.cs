using System;
using UnityEngine;
using UnityEngine.Audio;

[Serializable]
public class SoundCue
{
    [SerializeField] private string _id;
    [SerializeField] private SoundCategory _category = SoundCategory.Sfx;
    [SerializeField] private AudioClip[] _clips;
    [SerializeField] private AudioMixerGroup _mixerGroup;
    [SerializeField, Range(0f, 1f)] private float _volume = 1f;
    [SerializeField] private Vector2 _pitchRange = Vector2.one;
    [SerializeField, Range(0f, 1f)] private float _spatialBlend = 1f;
    [SerializeField, Range(0f, 1f)] private float _stereoPan;
    [SerializeField, Range(0, 256)] private int _priority = 128;
    [SerializeField] private bool _loop;
    [SerializeField, Min(0f)] private float _cooldown;
    [SerializeField, Min(0)] private int _maxInstances;
    [SerializeField] private bool _emitNoise;
    [SerializeField, Min(0.1f)] private float _noiseRadius = 8f;

    public string Id => _id;
    public SoundCategory Category => _category;
    public AudioMixerGroup MixerGroup => _mixerGroup;
    public float Volume => _volume;
    public float SpatialBlend => _spatialBlend;
    public float StereoPan => _stereoPan;
    public int Priority => _priority;
    public bool Loop => _loop;
    public float Cooldown => _cooldown;
    public int MaxInstances => _maxInstances;
    public bool EmitNoise => _emitNoise;
    public float NoiseRadius => _noiseRadius;
    public bool HasClips => _clips != null && _clips.Length > 0;

    public AudioClip PickClip()
    {
        if (!HasClips)
            return null;

        return _clips[UnityEngine.Random.Range(0, _clips.Length)];
    }

    public float PickPitch()
    {
        float min = Mathf.Min(_pitchRange.x, _pitchRange.y);
        float max = Mathf.Max(_pitchRange.x, _pitchRange.y);
        return Mathf.Approximately(min, max) ? min : UnityEngine.Random.Range(min, max);
    }
}
