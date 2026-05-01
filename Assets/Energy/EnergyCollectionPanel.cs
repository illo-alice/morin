using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnergyCollectionPanel : MonoBehaviour
{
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
    [SerializeField] private string _completedText = "Collection limit reached";

    private bool _collectionStarted;
    private int _collectionsCompleted;
    private string _startButtonDefaultText;

    public event Action<Recipe.Key, int> CollectionStarted;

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

    private void Awake()
    {
        if (_startButtonText != null)
            _startButtonDefaultText = _startButtonText.text;

        _biomeFilter.Initialize(BiomeTypeEnum.Values);
        _mobFilter.Initialize(MobTypeEnum.Values);
        _spiritFilter.Initialize(SpiritTypeEnum.Values);
        _mobLevelFilter.Initialize(MobLevelEnum.Values);
        SetProgress(0f);
        SetNextIngredient(null);
        RefreshStartState();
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

    public void SetNextIngredient(IngredientData ingredient)
    {
        if (_nextIngredientImage != null)
        {
            _nextIngredientImage.sprite = ingredient?.Icon;
            _nextIngredientImage.enabled = ingredient?.Icon != null;
        }

        if (_nextIngredientText != null)
            _nextIngredientText.text = ingredient != null ? ingredient.Name : _noNextIngredientText;
    }

    public void CompleteCollection()
    {
        if (!_collectionStarted)
            return;

        _collectionStarted = false;
        _collectionsCompleted++;
        SetNextIngredient(null);
        RefreshStartState();
    }

    private void StartCollection()
    {
        if (!CanStartCollection)
            return;

        _collectionStarted = true;
        SetInteractable(false);
        SetProgress(0f);

        if (_startButtonText != null)
            _startButtonText.text = _startedText;

        CollectionStarted?.Invoke(SelectedKey, RequiredIngredientCount);
    }

    private void RefreshStartState()
    {
        var canStart = CanStartCollection;
        SetInteractable(canStart);

        if (_startButtonText != null)
            _startButtonText.text = canStart ? _startButtonDefaultText : _completedText;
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

    [Serializable]
    private class BiomeFilter : EnumFilter<BiomeType>
    {
    }

    [Serializable]
    private class MobFilter : EnumFilter<MobType>
    {
    }

    [Serializable]
    private class SpiritFilter : EnumFilter<SpiritType>
    {
    }

    [Serializable]
    private class MobLevelFilter : EnumFilter<MobLevel>
    {
    }

    [Serializable]
    private class EnumFilter<T> where T : Enum
    {
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TMP_Text _valueText;

        private T[] _values = Array.Empty<T>();
        private int _index;

        public T Value => _values.Length > 0 ? _values[Mathf.Clamp(_index, 0, _values.Length - 1)] : default;

        public void Initialize(T[] values)
        {
            _values = values ?? Array.Empty<T>();
            _index = Mathf.Clamp(_index, 0, Mathf.Max(0, _values.Length - 1));
            RefreshText();
        }

        public void Bind()
        {
            if (_previousButton != null)
                _previousButton.onClick.AddListener(Previous);

            if (_nextButton != null)
                _nextButton.onClick.AddListener(Next);
        }

        public void Unbind()
        {
            if (_previousButton != null)
                _previousButton.onClick.RemoveListener(Previous);

            if (_nextButton != null)
                _nextButton.onClick.RemoveListener(Next);
        }

        public void SetInteractable(bool interactable)
        {
            if (_previousButton != null)
                _previousButton.interactable = interactable;

            if (_nextButton != null)
                _nextButton.interactable = interactable;
        }

        private void Previous()
        {
            Move(-1);
        }

        private void Next()
        {
            Move(1);
        }

        private void Move(int delta)
        {
            if (_values.Length == 0)
                return;

            _index = (_index + delta + _values.Length) % _values.Length;
            RefreshText();
        }

        private void RefreshText()
        {
            if (_valueText != null)
                _valueText.text = _values.Length > 0 ? Value.ToString() : string.Empty;
        }
    }
}
