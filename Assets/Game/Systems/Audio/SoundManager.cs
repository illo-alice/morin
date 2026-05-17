using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class SoundManager : MonoBehaviour
{
    [Header("Library")]
    [SerializeField] private SoundLibrary _library;
    [SerializeField] private bool _dontDestroyOnLoad = true;

    [Header("Sources")]
    [SerializeField, Min(1)] private int _initialPoolSize = 16;
    [SerializeField, Min(1)] private int _maxPoolSize = 64;
    [SerializeField] private AudioSource _musicSourceA;
    [SerializeField] private AudioSource _musicSourceB;

    [Header("Mixer")]
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private string _masterVolumeParameter = "MasterVolume";
    [SerializeField] private string _musicVolumeParameter = "MusicVolume";
    [SerializeField] private string _sfxVolumeParameter = "SfxVolume";
    [SerializeField] private string _uiVolumeParameter = "UiVolume";
    [SerializeField] private string _ambienceVolumeParameter = "AmbienceVolume";

    private const float MinDecibels = -80f;
    private const string PlayerPrefsPrefix = "Audio.Volume.";

    private readonly Queue<AudioSource> _freeSources = new();
    private readonly List<AudioSource> _allSources = new();
    private readonly Dictionary<string, float> _lastPlayTimes = new();
    private readonly Dictionary<string, int> _activeInstances = new();
    private readonly Dictionary<SoundCategory, float> _categoryVolumes = new();

    private AudioSource _activeMusicSource;
    private AudioSource _idleMusicSource;
    private Coroutine _musicFadeRoutine;

    public static SoundManager Instance => G.TryGet<SoundManager>(out var instance) ? instance : null;
    public static bool HasInstance => G.TryGet<SoundManager>(out _);

    private void Awake()
    {
        if (G.TryGet<SoundManager>(out var instance) && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        G.Register(this);

        if (_dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);

        EnsureMusicSources();
        WarmPool();
        LoadVolumes();
    }

    private void OnDestroy()
    {
        G.Unregister(this);
    }

    private void Update()
    {
        for (var i = _allSources.Count - 1; i >= 0; i--)
        {
            var source = _allSources[i];

            if (source == null || source.isPlaying || source.loop || _freeSources.Contains(source))
                continue;

            ReleaseSource(source);
        }
    }

    public static SoundHandle Play(string id, float volumeMultiplier = 1f)
    {
        return Instance != null ? Instance.PlayCue(id, null, null, volumeMultiplier) : default;
    }

    public static SoundHandle PlayAt(string id, Vector3 position, GameObject sourceObject = null, float volumeMultiplier = 1f)
    {
        return Instance != null ? Instance.PlayCue(id, position, sourceObject, volumeMultiplier) : default;
    }

    public static SoundHandle PlayOn(string id, Transform parent, float volumeMultiplier = 1f)
    {
        if (Instance == null || parent == null)
            return default;

        return Instance.PlayCue(id, parent.position, parent.gameObject, volumeMultiplier, parent);
    }

    public static void PlayMusic(string id, float fadeDuration = 0.75f)
    {
        if (Instance != null)
            Instance.PlayMusicCue(id, fadeDuration);
    }

    public static void StopMusic(float fadeDuration = 0.5f)
    {
        if (Instance != null)
            Instance.StopMusicInternal(fadeDuration);
    }

    public static void SetVolume(SoundCategory category, float volume)
    {
        if (Instance != null)
            Instance.SetCategoryVolume(category, volume);
    }

    public static float GetVolume(SoundCategory category)
    {
        return Instance != null ? Instance.GetCategoryVolume(category) : 1f;
    }

    public SoundHandle PlayClip(AudioClip clip, SoundCategory category = SoundCategory.Sfx, Vector3? position = null, float volume = 1f)
    {
        if (clip == null)
            return default;

        var source = GetSource();
        ConfigureSource(source, clip, null, category, volume, 1f, position.HasValue ? 1f : 0f, 0f, 128, false);

        if (position.HasValue)
            source.transform.position = position.Value;

        source.Play();
        return new SoundHandle(source, source.GetInstanceID());
    }

    public SoundHandle PlayCue(string id, Vector3? position = null, GameObject sourceObject = null, float volumeMultiplier = 1f, Transform parent = null)
    {
        if (_library == null || !_library.TryGetCue(id, out var cue))
        {
            Debug.LogWarning($"Sound cue '{id}' was not found.", this);
            return default;
        }

        return PlayCue(cue, position, sourceObject, volumeMultiplier, parent);
    }

    public SoundHandle PlayCue(SoundCue cue, Vector3? position = null, GameObject sourceObject = null, float volumeMultiplier = 1f, Transform parent = null)
    {
        if (cue == null || !cue.HasClips || IsOnCooldown(cue) || HasTooManyInstances(cue))
            return default;

        var clip = cue.PickClip();

        if (clip == null)
            return default;

        var source = GetSource();
        source.transform.SetParent(parent != null ? parent : transform);
        source.transform.position = position ?? transform.position;

        ConfigureSource(
            source,
            clip,
            cue.MixerGroup,
            cue.Category,
            cue.Volume * Mathf.Max(0f, volumeMultiplier),
            cue.PickPitch(),
            position.HasValue ? cue.SpatialBlend : 0f,
            cue.StereoPan,
            cue.Priority,
            cue.Loop
        );

        RegisterPlay(cue, clip);
        source.Play();

        if (cue.EmitNoise)
            FsmNoiseEmitter.EmitNoise(source.transform.position, cue.NoiseRadius, sourceObject);

        return new SoundHandle(source, source.GetInstanceID());
    }

    public void PlayMusicCue(string id, float fadeDuration = 0.75f)
    {
        if (_library == null || !_library.TryGetCue(id, out var cue))
        {
            Debug.LogWarning($"Music cue '{id}' was not found.", this);
            return;
        }

        var clip = cue.PickClip();

        if (clip == null)
            return;

        if (_musicFadeRoutine != null)
            StopCoroutine(_musicFadeRoutine);

        _musicFadeRoutine = StartCoroutine(CrossfadeMusic(cue, clip, Mathf.Max(0f, fadeDuration)));
    }

    public void StopMusicInternal(float fadeDuration)
    {
        if (_musicFadeRoutine != null)
            StopCoroutine(_musicFadeRoutine);

        _musicFadeRoutine = StartCoroutine(FadeOutMusic(Mathf.Max(0f, fadeDuration)));
    }

    public void SetCategoryVolume(SoundCategory category, float volume)
    {
        volume = Mathf.Clamp01(volume);
        _categoryVolumes[category] = volume;
        UnityEngine.PlayerPrefs.SetFloat(PlayerPrefsPrefix + category, volume);
        UnityEngine.PlayerPrefs.Save();
        ApplyMixerVolume(category, volume);
    }

    public float GetCategoryVolume(SoundCategory category)
    {
        return _categoryVolumes.TryGetValue(category, out var volume) ? volume : 1f;
    }

    private void EnsureMusicSources()
    {
        _musicSourceA = EnsureChildSource(_musicSourceA, "Music Source A");
        _musicSourceB = EnsureChildSource(_musicSourceB, "Music Source B");
        _musicSourceA.loop = true;
        _musicSourceB.loop = true;
        _activeMusicSource = _musicSourceA;
        _idleMusicSource = _musicSourceB;
    }

    private AudioSource EnsureChildSource(AudioSource source, string sourceName)
    {
        if (source != null)
            return source;

        var sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform);
        sourceObject.transform.localPosition = Vector3.zero;
        return sourceObject.AddComponent<AudioSource>();
    }

    private void WarmPool()
    {
        for (var i = 0; i < _initialPoolSize; i++)
            ReleaseSource(CreateSource());
    }

    private AudioSource CreateSource()
    {
        var sourceObject = new GameObject("Pooled Audio Source");
        sourceObject.transform.SetParent(transform);
        sourceObject.transform.localPosition = Vector3.zero;

        var source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        _allSources.Add(source);
        return source;
    }

    private AudioSource GetSource()
    {
        if (_freeSources.Count > 0)
            return _freeSources.Dequeue();

        if (_allSources.Count < _maxPoolSize)
            return CreateSource();

        var source = _allSources[0];
        source.Stop();
        return source;
    }

    private void ReleaseSource(AudioSource source)
    {
        if (source == null)
            return;

        source.Stop();
        source.clip = null;
        source.loop = false;
        source.transform.SetParent(transform);
        source.transform.localPosition = Vector3.zero;

        if (!_freeSources.Contains(source))
            _freeSources.Enqueue(source);
    }

    private void ConfigureSource(
        AudioSource source,
        AudioClip clip,
        AudioMixerGroup mixerGroup,
        SoundCategory category,
        float volume,
        float pitch,
        float spatialBlend,
        float stereoPan,
        int priority,
        bool loop
    )
    {
        source.clip = clip;
        source.outputAudioMixerGroup = mixerGroup;
        source.volume = Mathf.Clamp01(volume) * GetCategoryVolume(category) * GetCategoryVolume(SoundCategory.Master);
        source.pitch = pitch;
        source.spatialBlend = spatialBlend;
        source.panStereo = stereoPan;
        source.priority = priority;
        source.loop = loop;
        source.playOnAwake = false;
    }

    private bool IsOnCooldown(SoundCue cue)
    {
        if (cue.Cooldown <= 0f)
            return false;

        return _lastPlayTimes.TryGetValue(cue.Id, out var lastPlayTime) && Time.time - lastPlayTime < cue.Cooldown;
    }

    private bool HasTooManyInstances(SoundCue cue)
    {
        if (cue.MaxInstances <= 0)
            return false;

        return _activeInstances.TryGetValue(cue.Id, out var count) && count >= cue.MaxInstances;
    }

    private void RegisterPlay(SoundCue cue, AudioClip clip)
    {
        _lastPlayTimes[cue.Id] = Time.time;

        if (cue.MaxInstances <= 0)
            return;

        _activeInstances.TryGetValue(cue.Id, out var count);
        _activeInstances[cue.Id] = count + 1;
        StartCoroutine(ReleaseInstanceAfterDelay(cue.Id, clip != null ? clip.length : 0f));
    }

    private IEnumerator ReleaseInstanceAfterDelay(string id, float delay)
    {
        yield return new WaitForSeconds(Mathf.Max(0.01f, delay));

        if (!_activeInstances.TryGetValue(id, out var count))
            yield break;

        count--;

        if (count <= 0)
            _activeInstances.Remove(id);
        else
            _activeInstances[id] = count;
    }

    private IEnumerator CrossfadeMusic(SoundCue cue, AudioClip clip, float fadeDuration)
    {
        var next = _idleMusicSource;
        var previous = _activeMusicSource;

        ConfigureSource(next, clip, cue.MixerGroup, SoundCategory.Music, cue.Volume, cue.PickPitch(), 0f, 0f, cue.Priority, true);
        next.volume = 0f;
        next.Play();

        if (fadeDuration <= 0f)
        {
            next.volume = cue.Volume * GetCategoryVolume(SoundCategory.Music) * GetCategoryVolume(SoundCategory.Master);
            previous.Stop();
        }
        else
        {
            float elapsed = 0f;
            float previousStartVolume = previous.volume;
            float nextTargetVolume = cue.Volume * GetCategoryVolume(SoundCategory.Music) * GetCategoryVolume(SoundCategory.Master);

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                next.volume = Mathf.Lerp(0f, nextTargetVolume, t);
                previous.volume = Mathf.Lerp(previousStartVolume, 0f, t);
                yield return null;
            }

            previous.Stop();
            next.volume = nextTargetVolume;
        }

        _activeMusicSource = next;
        _idleMusicSource = previous;
        _musicFadeRoutine = null;
    }

    private IEnumerator FadeOutMusic(float fadeDuration)
    {
        var source = _activeMusicSource;
        float startVolume = source.volume;

        if (fadeDuration <= 0f)
        {
            source.Stop();
            _musicFadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        source.Stop();
        _musicFadeRoutine = null;
    }

    private void LoadVolumes()
    {
        SetLoadedVolume(SoundCategory.Master);
        SetLoadedVolume(SoundCategory.Music);
        SetLoadedVolume(SoundCategory.Sfx);
        SetLoadedVolume(SoundCategory.Ui);
        SetLoadedVolume(SoundCategory.Ambience);
    }

    private void SetLoadedVolume(SoundCategory category)
    {
        float volume = UnityEngine.PlayerPrefs.GetFloat(PlayerPrefsPrefix + category, 1f);
        _categoryVolumes[category] = volume;
        ApplyMixerVolume(category, volume);
    }

    private void ApplyMixerVolume(SoundCategory category, float volume)
    {
        if (_mixer == null)
            return;

        string parameter = GetMixerParameter(category);

        if (string.IsNullOrWhiteSpace(parameter))
            return;

        _mixer.SetFloat(parameter, VolumeToDecibels(volume));
    }

    private string GetMixerParameter(SoundCategory category)
    {
        return category switch
        {
            SoundCategory.Master => _masterVolumeParameter,
            SoundCategory.Music => _musicVolumeParameter,
            SoundCategory.Sfx => _sfxVolumeParameter,
            SoundCategory.Ui => _uiVolumeParameter,
            SoundCategory.Ambience => _ambienceVolumeParameter,
            _ => null
        };
    }

    private static float VolumeToDecibels(float volume)
    {
        return volume <= 0.0001f ? MinDecibels : Mathf.Log10(volume) * 20f;
    }
}
