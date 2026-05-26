using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnergyCollectionPanel : MonoBehaviour, IPropDeltaHandler, IBuildingBootable
{
    [SerializeField] private int _sequenceNumber = 100;
    [SerializeField] private Building _building;
    [SerializeField] private BiomeFilter _biomeFilter;
    [SerializeField] private MobFilter _mobFilter;
    [SerializeField] private SpiritFilter _spiritFilter;
    [SerializeField] private MobLevelFilter _mobLevelFilter;
    [SerializeField] private Button _startButton;
    [SerializeField] private TMP_Text _startButtonText;
    [SerializeField] private Slider _progressBar;
    [SerializeField] private Image _nextIngredientImage;
    [SerializeField] private TMP_Text _nextIngredientText;
    [SerializeField] private string _startedText = "Collection started";
    [SerializeField] private string _noNextIngredientText = "No ingredient needed";
    [SerializeField] private string _completedText = "House limit reached";

    private bool _collectionStarted;
    private int _collectionsCompleted;
    private string _startButtonDefaultText;

    public event Action<Recipe.Key, int> CollectionStarted;
    public event Action CollectionCompleted;
    public event Action AllCollectionsCompleted;

    public bool CollectionStartedState => _collectionStarted;
    public Recipe.Key SelectedKey => new(
        _biomeFilter.Value,
        _mobFilter.Value,
        _spiritFilter.Value,
        _mobLevelFilter.Value
    );

    public int RequiredIngredientCount => GetRequiredIngredientCount(_mobLevelFilter.Value);
    public int MaxCollections => _building != null && _building.Data != null ? Mathf.Max(0, _building.Data.energyCount) : int.MaxValue;
    public bool CanStartCollection => !_collectionStarted && _collectionsCompleted < MaxCollections;
    public bool HasCompletedAllCollections => _collectionsCompleted >= MaxCollections;
    public int SequenceNumber => _sequenceNumber;

    public void Boot(Building building)
    {
        if (building != null)
            _building = building;

        RefreshView();
    }

    private void Awake()
    {
        if (_building == null)
            _building = GetComponentInParent<Building>(true);

        if (_startButtonText != null)
            _startButtonDefaultText = _startButtonText.text;

        _biomeFilter.Initialize(BiomeTypeEnum.Values);
        _mobFilter.Initialize(MobTypeEnum.Values);
        _spiritFilter.Initialize(SpiritTypeEnum.Values);
        _mobLevelFilter.Initialize(MobLevelEnum.Values);
        SetProgress(0f);
        SetNextIngredient(null);
        RefreshView();
    }

    private void OnEnable()
    {
        _biomeFilter.Bind();
        _mobFilter.Bind();
        _spiritFilter.Bind();
        _mobLevelFilter.Bind();

        if (_startButton != null)
            _startButton.onClick.AddListener(StartCollection);
    }

    private void OnDisable()
    {
        _biomeFilter.Unbind();
        _mobFilter.Unbind();
        _spiritFilter.Unbind();
        _mobLevelFilter.Unbind();

        if (_startButton != null)
            _startButton.onClick.RemoveListener(StartCollection);
    }

    public void SetProgress(float progress)
    {
        if (_progressBar == null)
            return;

        _progressBar.minValue = 0f;
        _progressBar.maxValue = 1f;
        _progressBar.value = Mathf.Clamp01(progress);
    }

    public void SetProgress(int loadedCount, int requiredCount)
    {
        SetProgress(requiredCount <= 0 ? 0f : loadedCount / (float)requiredCount);
    }

    public void SetNextIngredient(CMSContent ingredient)
    {
        if (_nextIngredientImage != null)
        {
            var icon = ingredient != null && ingredient.TryGet<IInventoryIconFeature>(out var inventoryIcon)
                ? inventoryIcon.InventoryIcon
                : null;
            _nextIngredientImage.sprite = icon;
            _nextIngredientImage.enabled = icon != null;
        }

        if (_nextIngredientText != null)
        {
            var displayName = ingredient != null && ingredient.TryGet<IContentDisplayFeature>(out var display)
                ? display.DisplayName
                : null;
            _nextIngredientText.text = !string.IsNullOrWhiteSpace(displayName)
                ? displayName
                : GameLocalization.Translate(_noNextIngredientText);
        }
    }

    public void CompleteCollection()
    {
        if (!_collectionStarted)
            return;

        _collectionStarted = false;
        _collectionsCompleted++;
        SetNextIngredient(null);
        RefreshView();
        CollectionCompleted?.Invoke();

        if (HasCompletedAllCollections)
            AllCollectionsCompleted?.Invoke();
    }

    private void StartCollection()
    {
        if (!CanStartCollection)
            return;

        _collectionStarted = true;
        SetProgress(0f);
        RefreshView();

        CollectionStarted?.Invoke(SelectedKey, RequiredIngredientCount);
    }

    private void RefreshView()
    {
        SetInteractable(CanStartCollection);

        if (_startButtonText != null)
            _startButtonText.text = GetStartButtonText();
    }

    private string GetStartButtonText()
    {
        if (_collectionStarted)
            return GameLocalization.Translate(_startedText);

        return _collectionsCompleted < MaxCollections
            ? GameLocalization.Translate(_startButtonDefaultText)
            : GameLocalization.Translate(_completedText);
    }

    private void SetInteractable(bool interactable)
    {
        _biomeFilter.SetInteractable(interactable);
        _mobFilter.SetInteractable(interactable);
        _spiritFilter.SetInteractable(interactable);
        _mobLevelFilter.SetInteractable(interactable);

        if (_startButton != null)
            _startButton.interactable = interactable;
    }

    private static int GetRequiredIngredientCount(MobLevel mobLevel)
    {
        return mobLevel switch
        {
            MobLevel.Weak => 3,
            MobLevel.Normal => 6,
            MobLevel.Strong => 9,
            _ => 0
        };
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        deltaJson = JsonUtility.ToJson(CaptureDeltaData());
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        var delta = JsonUtility.FromJson<Delta>(deltaJson);
        ApplyDeltaData(delta);
    }

    public Delta CaptureDeltaData()
    {
        return new Delta
        {
            collectionStarted = _collectionStarted,
            collectionsCompleted = _collectionsCompleted,
            biome = _biomeFilter.Value,
            spirit = _spiritFilter.Value,
            mob = _mobFilter.Value,
            mobLevel = _mobLevelFilter.Value
        };
    }

    public void ApplyDeltaData(Delta delta)
    {
        _collectionStarted = delta.collectionStarted;
        _collectionsCompleted = delta.collectionsCompleted;
        _biomeFilter.Value = delta.biome;
        _mobFilter.Value = delta.mob;
        _spiritFilter.Value = delta.spirit;
        _mobLevelFilter.Value = delta.mobLevel;

        RefreshView();
    }

    [Serializable]
    public struct Delta
    {
        public bool collectionStarted;
        public int collectionsCompleted;
        public BiomeType biome;
        public MobLevel mobLevel;
        public SpiritType spirit;
        public MobType mob;
    }
}
