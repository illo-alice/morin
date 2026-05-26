using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BackpackCraftGraphPage : MonoBehaviour
{
    [SerializeField] private BackpackRecipeIngredientUI _ingredientPrefab;
    [SerializeField] private Transform _allIngredientsRoot;
    [SerializeField] private Transform _resultRoot;
    [SerializeField] private ScrollRect _allIngredientsScrollRect;
    [SerializeField] private ScrollRect _resultScrollRect;
    [SerializeField] private Toggle _craftToToggle;
    [SerializeField] private TextMeshProUGUI _modeLabel;
    [SerializeField] private TextMeshProUGUI _infoText;

    private readonly List<BackpackRecipeIngredientUI> _poolItems = new();
    private readonly List<BackpackRecipeIngredientUI> _resultItems = new();
    private CMSContent _selectedIngredient;
    private BackpackRecipeIngredientAction _selectedAction = BackpackRecipeIngredientAction.Sources;
    private Coroutine _renderWhenReadyRoutine;

    private void Awake()
    {
        ResolveScrollRects();

        if (_craftToToggle != null)
            _craftToToggle.onValueChanged.AddListener(OnModeChanged);
    }

    private void OnEnable()
    {
        RestartRenderWhenReady();
    }

    private void OnDisable()
    {
        StopRenderWhenReady();
    }

    private void OnDestroy()
    {
        if (_craftToToggle != null)
            _craftToToggle.onValueChanged.RemoveListener(OnModeChanged);
    }

    public void ShowIngredient(CMSContent ingredient)
    {
        ShowIngredient(ingredient, BackpackRecipeIngredientAction.Sources);
    }

    public void ShowIngredient(CMSContent ingredient, BackpackRecipeIngredientAction action)
    {
        if (ingredient == null)
            return;

        _selectedIngredient = ingredient;
        _selectedAction = action;

        if (_craftToToggle != null)
            _craftToToggle.SetIsOnWithoutNotify(_selectedAction == BackpackRecipeIngredientAction.Makes);

        if (isActiveAndEnabled)
            RestartRenderWhenReady();
    }

    private void OnModeChanged(bool showMakes)
    {
        _selectedAction = showMakes
            ? BackpackRecipeIngredientAction.Makes
            : BackpackRecipeIngredientAction.Sources;
        RenderResult();
    }

    private void RenderPool()
    {
        ClearItems(_poolItems);

        if (_ingredientPrefab == null || _allIngredientsRoot == null || !HasPoolItems())
            return;

        for (var biomeIndex = 0; biomeIndex < BiomeTypeEnum.Values.Length; biomeIndex++)
        {
            var pool = IngredientContent.GetBiomeIngredients(BiomeTypeEnum.Values[biomeIndex]);

            for (var i = 0; i < pool.Length; i++)
                AddItem(_poolItems, _allIngredientsRoot, pool[i], OnIngredientActionRequested);
        }

        if (_selectedIngredient == null && _poolItems.Count > 0)
            SelectIngredientFromFirstRenderedItem();

        RefreshPoolSelection();
        RebuildLayout(_allIngredientsRoot);
        ScrollUpperToSelected(false);
    }

    private void SelectIngredientFromFirstRenderedItem()
    {
        for (var biomeIndex = 0; biomeIndex < BiomeTypeEnum.Values.Length; biomeIndex++)
        {
            var pool = IngredientContent.GetBiomeIngredients(BiomeTypeEnum.Values[biomeIndex]);

            if (pool.Length <= 0)
                continue;

            _selectedIngredient = pool[0];
            return;
        }
    }

    private void RestartRenderWhenReady()
    {
        if (!isActiveAndEnabled)
            return;

        StopRenderWhenReady();
        _renderWhenReadyRoutine = StartCoroutine(RenderWhenReadyRoutine());
    }

    private void StopRenderWhenReady()
    {
        if (_renderWhenReadyRoutine == null)
            return;

        StopCoroutine(_renderWhenReadyRoutine);
        _renderWhenReadyRoutine = null;
    }

    private IEnumerator RenderWhenReadyRoutine()
    {
        RenderPool();
        RenderResult();

        while (isActiveAndEnabled && !HasPoolItems())
            yield return null;

        RenderPool();
        RenderResult();
        _renderWhenReadyRoutine = null;
    }

    private static bool HasPoolItems()
    {
        foreach (var pair in IngredientContent.GetPoolsByBiome())
        {
            var pool = pair.Value;

            if (pool != null && pool.Length > 0)
                return true;
        }

        return false;
    }

    private void SelectIngredient(
        CMSContent ingredient,
        BackpackRecipeIngredientAction action,
        bool scrollToSelection)
    {
        if (ingredient == null)
            return;

        _selectedIngredient = ingredient;
        _selectedAction = action;

        if (_craftToToggle != null)
            _craftToToggle.SetIsOnWithoutNotify(_selectedAction == BackpackRecipeIngredientAction.Makes);

        RefreshPoolSelection();

        if (scrollToSelection)
            ScrollUpperToSelected(false);

        RenderResult();
    }

    private void OnIngredientActionRequested(CMSContent ingredient, BackpackRecipeIngredientAction action)
    {
        SelectIngredient(ingredient, action, true);
    }

    private void RenderResult()
    {
        ClearItems(_resultItems);

        if (_selectedIngredient == null || _ingredientPrefab == null || _resultRoot == null)
        {
            UpdateInfoText(false);
            return;
        }

        if (_infoText != null && _modeLabel != null && _modeLabel != _infoText)
            _modeLabel.text = _selectedAction == BackpackRecipeIngredientAction.Makes
                ? GameLocalization.Translate("Makes")
                : GameLocalization.Translate("Sources");

        if (_selectedAction == BackpackRecipeIngredientAction.Makes)
            RenderMakes();
        else
            RenderSources();

        UpdateInfoText(_resultItems.Count > 0);
        RebuildLayout(_resultRoot);
        ResetScrollToTop(_resultScrollRect);
    }

    private void UpdateInfoText(bool hasResult)
    {
        var infoText = _infoText != null ? _infoText : _modeLabel;

        if (infoText == null)
            return;

        if (_selectedIngredient == null)
        {
            infoText.text = string.Empty;
            return;
        }

        var ingredientName = "Ingredient";

        if (_selectedIngredient.TryGet<IContentDisplayFeature>(out var display) &&
            !string.IsNullOrWhiteSpace(display.DisplayName))
        {
            ingredientName = display.DisplayName;
        }

        if (!hasResult)
        {
            infoText.text = _selectedAction == BackpackRecipeIngredientAction.Makes
                ? FormatNoMakesText(ingredientName)
                : FormatNoSourcesText(ingredientName);
            return;
        }

        infoText.text = _selectedAction == BackpackRecipeIngredientAction.Makes
            ? FormatMakesText(ingredientName)
            : FormatSourcesText(ingredientName);
    }

    private static string FormatNoMakesText(string ingredientName)
    {
        return GameLocalization.IsRussian
            ? $"Нет ингредиентов, содержащих {ingredientName}!"
            : $"No ingredients contain {ingredientName}!";
    }

    private static string FormatNoSourcesText(string ingredientName)
    {
        return GameLocalization.IsRussian
            ? $"{ingredientName} не содержит других ингредиентов!"
            : $"{ingredientName} does not contain any ingredients!";
    }

    private static string FormatMakesText(string ingredientName)
    {
        return GameLocalization.IsRussian
            ? $"Ингредиенты, содержащие {ingredientName}:"
            : $"Ingredients containing {ingredientName}:";
    }

    private static string FormatSourcesText(string ingredientName)
    {
        return GameLocalization.IsRussian
            ? $"Состав ингредиента {ingredientName}:"
            : $"{ingredientName} composition is below:";
    }

    private void RenderSources()
    {
        if (!BackpackRecipeIngredientRelations.HasSources(_selectedIngredient))
            return;

        if (!_selectedIngredient.TryGet<IngredientData>(out var selectedIngredient))
            return;

        for (var i = 0; i < selectedIngredient.From.Count; i++)
        {
            var from = selectedIngredient.From[i];
            var fromContent = FindContentForIngredient(from.ingredient);

            if (fromContent == null)
                continue;

            for (var count = 0; count < from.count; count++)
                AddItem(_resultItems, _resultRoot, fromContent, OnIngredientActionRequested);
        }
    }

    private void RenderMakes()
    {
        BackpackRecipeIngredientRelations.ForEachIngredientMadeFrom(
            _selectedIngredient,
            candidate => AddItem(_resultItems, _resultRoot, candidate, OnIngredientActionRequested)
        );
    }

    private static CMSContent FindContentForIngredient(IngredientData ingredient)
    {
        if (ingredient == null)
            return null;

        var pool = IngredientContent.GetBiomeIngredients(ingredient.BiomeType);

        for (var i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null && pool[i].Get<IngredientData>() == ingredient)
                return pool[i];
        }

        return null;
    }

    private void AddItem(
        List<BackpackRecipeIngredientUI> items,
        Transform root,
        CMSContent ingredient,
        System.Action<CMSContent, BackpackRecipeIngredientAction> onActionRequested)
    {
        if (ingredient == null)
            return;

        var item = Instantiate(_ingredientPrefab, root);
        item.Bind(ingredient, onActionRequested);
        item.SetActionButtonsVisible(
            BackpackRecipeIngredientRelations.HasSources(ingredient),
            BackpackRecipeIngredientRelations.HasMakes(ingredient)
        );
        items.Add(item);
    }

    private void RefreshPoolSelection()
    {
        for (var i = 0; i < _poolItems.Count; i++)
        {
            if (_poolItems[i] != null)
                _poolItems[i].SetSelected(_poolItems[i].Ingredient == _selectedIngredient);
        }
    }

    private static void ClearItems(List<BackpackRecipeIngredientUI> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] != null)
                Destroy(items[i].gameObject);
        }

        items.Clear();
    }

    private void ResolveScrollRects()
    {
        if (_allIngredientsScrollRect == null && _allIngredientsRoot != null)
            _allIngredientsScrollRect = _allIngredientsRoot.GetComponentInParent<ScrollRect>();

        if (_resultScrollRect == null && _resultRoot != null)
            _resultScrollRect = _resultRoot.GetComponentInParent<ScrollRect>();
    }

    private void ScrollUpperToSelected(bool keepVelocity)
    {
        ResolveScrollRects();

        if (_allIngredientsScrollRect == null || _allIngredientsRoot is not RectTransform content)
            return;

        var selectedItem = FindPoolItem(_selectedIngredient);

        if (selectedItem == null || selectedItem.transform is not RectTransform item)
            return;

        Canvas.ForceUpdateCanvases();
        RebuildLayout(_allIngredientsRoot);

        var viewport = _allIngredientsScrollRect.viewport != null
            ? _allIngredientsScrollRect.viewport
            : _allIngredientsScrollRect.GetComponent<RectTransform>();

        if (viewport == null || content.rect.height <= viewport.rect.height)
            return;

        var itemTop = -item.anchoredPosition.y;
        var itemCenter = itemTop + item.rect.height * 0.5f;
        var targetY = Mathf.Clamp(
            itemCenter - viewport.rect.height * 0.5f,
            0f,
            content.rect.height - viewport.rect.height
        );
        var normalizedPosition = 1f - targetY / (content.rect.height - viewport.rect.height);

        _allIngredientsScrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPosition);

        if (!keepVelocity)
            _allIngredientsScrollRect.velocity = Vector2.zero;
    }

    private BackpackRecipeIngredientUI FindPoolItem(CMSContent ingredient)
    {
        for (var i = 0; i < _poolItems.Count; i++)
        {
            if (_poolItems[i] != null && _poolItems[i].Ingredient == ingredient)
                return _poolItems[i];
        }

        return null;
    }

    private static void ResetScrollToTop(ScrollRect scrollRect)
    {
        if (scrollRect == null)
            return;

        scrollRect.verticalNormalizedPosition = 1f;
        scrollRect.velocity = Vector2.zero;
    }

    private static void RebuildLayout(Transform root)
    {
        if (root is RectTransform rect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }
}
