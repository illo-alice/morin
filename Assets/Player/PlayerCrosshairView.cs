using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerCrosshairView : MonoBehaviour
{
    private static PlayerCrosshairView _instance;

    [SerializeField] private Image _crosshairImage;
    [SerializeField] private Sprite _defaultSprite;
    [SerializeField] private string _defaultId = "default";
    [SerializeField] private List<CrosshairIcon> _icons = new();

    private readonly Dictionary<string, Sprite> _spritesById = new();
    private string _currentId;
    private PlayerActivityManager _activityManager;

    public static PlayerCrosshairView Instance
    {
        get
        {
            if (_instance != null)
                return _instance;

            _instance = FindFirstObjectByType<PlayerCrosshairView>();
            return _instance;
        }
    }

    public static PlayerCrosshairView Current => _instance;
    public static bool HasInstance => _instance != null;
    public string CurrentId => _currentId;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }

        _instance = this;

        ResolveActivityManager();
        RebuildDictionary();

        if (_defaultSprite == null && _crosshairImage != null)
            _defaultSprite = _crosshairImage.sprite;

        SetCrosshair(_defaultId);
        RefreshVisibility();
    }

    private void OnEnable()
    {
        ResolveActivityManager();
        if (_activityManager != null)
        {
            _activityManager.OnActiveActivityChanged.RemoveListener(OnActiveActivityChanged);
            _activityManager.OnActiveActivityChanged.AddListener(OnActiveActivityChanged);
        }

        RefreshVisibility();
    }

    private void OnDisable()
    {
        if (_activityManager != null)
            _activityManager.OnActiveActivityChanged.RemoveListener(OnActiveActivityChanged);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void OnValidate()
    {
        if (_defaultSprite == null && _crosshairImage != null)
            _defaultSprite = _crosshairImage.sprite;

        DisableRaycastTarget();
    }

    public void SetCrosshair(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            ResetCrosshair();
            return;
        }

        if (_spritesById.Count != _icons.Count + 1)
            RebuildDictionary();

        _currentId = id;

        if (_crosshairImage == null)
            return;

        _crosshairImage.sprite = _spritesById.TryGetValue(id, out var sprite) && sprite != null
            ? sprite
            : _defaultSprite;

        RefreshVisibility();
    }

    public void ResetCrosshair()
    {
        _currentId = _defaultId;

        if (_crosshairImage != null)
            _crosshairImage.sprite = _defaultSprite;

        RefreshVisibility();
    }

    public void RegisterCrosshair(string id, Sprite sprite)
    {
        if (string.IsNullOrWhiteSpace(id))
            return;

        _spritesById[id] = sprite;
    }

    public bool HasCrosshair(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        if (_spritesById.Count != _icons.Count + 1)
            RebuildDictionary();

        return _spritesById.ContainsKey(id);
    }

    private void RebuildDictionary()
    {
        _spritesById.Clear();

        if (!string.IsNullOrWhiteSpace(_defaultId))
            _spritesById[_defaultId] = _defaultSprite;

        for (var i = 0; i < _icons.Count; i++)
        {
            var icon = _icons[i];

            if (icon == null || string.IsNullOrWhiteSpace(icon.Id))
                continue;

            _spritesById[icon.Id] = icon.Sprite;
        }
    }

    private void OnActiveActivityChanged(PlayerActivityKind activityKind)
    {
        RefreshVisibility();
    }

    private void ResolveActivityManager()
    {
        _activityManager = PlayerActivityManager.Instance;
    }

    private void RefreshVisibility()
    {
        if (_crosshairImage == null)
            return;

        DisableRaycastTarget();

        var shouldShow = _activityManager == null || !_activityManager.HasActiveActivity;
        _crosshairImage.enabled = shouldShow;
    }

    private void DisableRaycastTarget()
    {
        if (_crosshairImage != null)
            _crosshairImage.raycastTarget = false;
    }

    [Serializable]
    private sealed class CrosshairIcon
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;

        public string Id => _id;
        public Sprite Sprite => _sprite;
    }
}
