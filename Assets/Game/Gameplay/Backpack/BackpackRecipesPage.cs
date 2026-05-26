using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BackpackRecipesPage : MonoBehaviour
{
    private RecipeGenerator _recipeGenerator;
    [SerializeField] private BackpackTabbedScreen _screen;
    [SerializeField] private BackpackCraftGraphPage _craftGraphPage;
    [SerializeField] private int _craftGraphPageIndex = 4;
    [SerializeField] private BackpackRecipeIngredientUI _ingredientPrefab;
    [SerializeField] private Transform _ingredientsRoot;
    [SerializeField] private TMP_Dropdown _biomeDropdown;
    [SerializeField] private TMP_Dropdown _mobDropdown;
    [SerializeField] private TMP_Dropdown _spiritDropdown;
    [SerializeField] private TMP_Dropdown _mobLevelDropdown;

    private readonly List<BackpackRecipeIngredientUI> _items = new();
    private RecipeFilter<BiomeType> _biomeFilter;
    private RecipeFilter<MobType> _mobFilter;
    private RecipeFilter<SpiritType> _spiritFilter;
    private RecipeFilter<MobLevel> _mobLevelFilter;

    private void Awake()
    {
        HideLegacyDropdowns();
        InitializeFilters();
        RefreshRecipe();
    }

    private void OnEnable()
    {
        RefreshRecipe();
    }

    private void OnDestroy()
    {
        _biomeFilter?.Dispose();
        _mobFilter?.Dispose();
        _spiritFilter?.Dispose();
        _mobLevelFilter?.Dispose();
    }

    public void SetRecipeGenerator(RecipeGenerator generator)
    {
        _recipeGenerator = generator;

        if (_recipeGenerator == null)
        {
            ClearItems();
            return;
        }

        RefreshRecipe();
    }
    
    private void OpenCraftGraph(CMSContent ingredient, BackpackRecipeIngredientAction action)
    {
        if (ingredient == null || _craftGraphPage == null)
            return;

        if (_screen != null)
            _screen.Show(_craftGraphPageIndex);

        _craftGraphPage.ShowIngredient(ingredient, action);
    }

    private void ClearItems()
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (_items[i] != null)
                Destroy(_items[i].gameObject);
        }

        _items.Clear();
    }

    private void HideLegacyDropdowns()
    {
        HideLegacyDropdown(_biomeDropdown);
        HideLegacyDropdown(_mobDropdown);
        HideLegacyDropdown(_spiritDropdown);
        HideLegacyDropdown(_mobLevelDropdown);
    }

    private static void HideLegacyDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown != null)
            dropdown.gameObject.SetActive(false);
    }

    private void InitializeFilters()
    {
        var root = transform.Find("Recipe Filters");

        if (root == null)
        {
            Debug.LogWarning($"{nameof(BackpackRecipesPage)} needs a child named 'Recipe Filters'.", this);
            return;
        }

        _biomeFilter = new RecipeFilter<BiomeType>(root, "Biome Filter", BiomeTypeEnum.Values, RefreshRecipe);
        _mobFilter = new RecipeFilter<MobType>(root, "Mob Filter", MobTypeEnum.Values, RefreshRecipe);
        _spiritFilter = new RecipeFilter<SpiritType>(root, "Spirit Filter", SpiritTypeEnum.Values, RefreshRecipe);
        _mobLevelFilter = new RecipeFilter<MobLevel>(root, "Level Filter", MobLevelEnum.Values, RefreshRecipe);
    }

    private void RefreshRecipe()
    {
        if (_recipeGenerator == null || !HasFilters())
            return;

        var key = new Recipe.Key(
            _biomeFilter.GetValue(BiomeTypeEnum.Values[0]),
            _mobFilter.GetValue(MobTypeEnum.Values[0]),
            _spiritFilter.GetValue(SpiritTypeEnum.Values[0]),
            _mobLevelFilter.GetValue(MobLevelEnum.Values[0])
        );

        RenderRecipe(_recipeGenerator.Get(key));
    }

    private bool HasFilters()
    {
        return _biomeFilter != null &&
               _mobFilter != null &&
               _spiritFilter != null &&
               _mobLevelFilter != null;
    }

    private void RenderRecipe(Recipe recipe)
    {
        ClearItems();

        if (recipe == null)
            return;

        for (var i = 0; i < recipe.items.Count; i++)
            AddIngredient(recipe.items[i]);
    }

    private void AddIngredient(CMSContent ingredient)
    {
        if (_ingredientPrefab == null || _ingredientsRoot == null || ingredient == null)
            return;

        var item = Instantiate(_ingredientPrefab, _ingredientsRoot);
        item.Bind(ingredient, OpenCraftGraph);
        item.SetActionButtonsVisible(
            BackpackRecipeIngredientRelations.HasSources(ingredient),
            BackpackRecipeIngredientRelations.HasMakes(ingredient)
        );
        _items.Add(item);
    }

    private sealed class RecipeFilter<T> : IDisposable where T : Enum
    {
        private readonly IReadOnlyList<T> _values;
        private readonly Button _previousButton;
        private readonly Button _nextButton;
        private readonly TextMeshProUGUI _valueText;
        private readonly Action _onChanged;
        private int _index;

        public RecipeFilter(
            Transform parent,
            string objectName,
            IReadOnlyList<T> values,
            Action onChanged)
        {
            var root = FindChildLoose(parent, objectName);

            if (root == null)
            {
                Debug.LogWarning($"Recipe filter '{objectName}' was not found under '{parent.name}'.");
                return;
            }

            _values = values;
            _onChanged = onChanged;
            _valueText = FindChildText(root, "Value");
            _previousButton = FindChildButton(root, "Previous Button", "Previus Button");
            _nextButton = FindChildButton(root, "Next Button");

            if (_previousButton == null || _nextButton == null || _valueText == null)
                return;

            _previousButton.onClick.AddListener(Previous);
            _nextButton.onClick.AddListener(Next);
            RefreshLabel();
        }

        public void Dispose()
        {
            if (_previousButton != null)
                _previousButton.onClick.RemoveListener(Previous);

            if (_nextButton != null)
                _nextButton.onClick.RemoveListener(Next);
        }

        public T GetValue(T fallback)
        {
            if (_values == null || _values.Count == 0)
                return fallback;

            return _values[Mathf.Clamp(_index, 0, _values.Count - 1)];
        }

        private void Previous()
        {
            Step(-1);
        }

        private void Next()
        {
            Step(1);
        }

        private void Step(int direction)
        {
            if (_values == null || _values.Count == 0)
                return;

            _index = (_index + direction + _values.Count) % _values.Count;
            RefreshLabel();
            _onChanged?.Invoke();
        }

        private void RefreshLabel()
        {
            if (_valueText == null)
                return;

            _valueText.text = GameLocalization.TranslateEnum(GetValue(default));
        }

        private static Button FindChildButton(Transform parent, params string[] names)
        {
            Transform buttonTransform = null;

            for (var i = 0; i < names.Length && buttonTransform == null; i++)
                buttonTransform = FindChildLoose(parent, names[i]);

            return buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
        }

        private static TextMeshProUGUI FindChildText(Transform parent, string name)
        {
            var child = FindChildLoose(parent, name);
            return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
        }

        private static Transform FindChildLoose(Transform parent, string name)
        {
            if (parent == null)
                return null;

            var normalizedName = NormalizeName(name);

            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);

                if (NormalizeName(child.name) == normalizedName)
                    return child;
            }

            return null;
        }

        private static string NormalizeName(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace(" ", string.Empty).ToLowerInvariant();
        }
    }

}
