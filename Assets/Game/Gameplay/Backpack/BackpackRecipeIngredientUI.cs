using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum BackpackRecipeIngredientAction
{
    Sources,
    Makes
}

public static class BackpackRecipeIngredientRelations
{
    public static bool HasSources(CMSContent ingredient)
    {
        return ingredient != null && ingredient.TryGet<IngredientData>(out var data) && data.From.Count > 0;
    }

    public static bool HasMakes(CMSContent ingredient)
    {
        var found = false;
        ForEachIngredientMadeFrom(ingredient, _ => found = true);
        return found;
    }

    public static void ForEachIngredientMadeFrom(CMSContent ingredient, Action<CMSContent> onMatch)
    {
        if (ingredient == null || !ingredient.TryGet<IngredientData>(out var ingredientData) || onMatch == null)
            return;

        for (var biomeIndex = 0; biomeIndex < BiomeTypeEnum.Values.Length; biomeIndex++)
        {
            var pool = IngredientContent.GetBiomeIngredients(BiomeTypeEnum.Values[biomeIndex]);

            for (var i = 0; i < pool.Length; i++)
            {
                var candidate = pool[i];

                if (IsMadeFrom(candidate, ingredientData))
                    onMatch(candidate);
            }
        }
    }

    private static bool IsMadeFrom(CMSContent candidate, IngredientData ingredient)
    {
        if (candidate == null || ingredient == null || !candidate.TryGet<IngredientData>(out var candidateData) || candidateData == ingredient)
            return false;

        for (var i = 0; i < candidateData.From.Count; i++)
        {
            if (candidateData.From[i].ingredient == ingredient)
                return true;
        }

        return false;
    }
}

public class BackpackRecipeIngredientUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image _background;
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private Button _sourcesButton;
    [SerializeField] private Button _makesButton;
    [SerializeField] private Button _graphButton;

    private CMSContent _ingredient;
    private Action<CMSContent, BackpackRecipeIngredientAction> _onActionRequested;
    private bool _sourcesAvailable;
    private bool _makesAvailable;
    private bool _buttonLayoutCached;
    private Vector2 _sourcesButtonPosition;
    private Vector2 _makesButtonPosition;

    public CMSContent Ingredient => _ingredient;

    public void Bind(CMSContent ingredient, Action<CMSContent, BackpackRecipeIngredientAction> onActionRequested)
    {
        _ingredient = ingredient;
        _onActionRequested = onActionRequested;

        if (_background != null)
            _background.color = GetBiomeColor(ingredient);

        IContentDisplayFeature display = null;
        IInventoryIconFeature inventoryIcon = null;
        ingredient?.TryGet(out display);
        ingredient?.TryGet(out inventoryIcon);

        if (_icon != null)
            _icon.sprite = inventoryIcon?.InventoryIcon;

        if (_nameText != null)
            _nameText.text = display?.DisplayName ?? string.Empty;

        if (_descriptionText != null)
            _descriptionText.text = display?.Description ?? string.Empty;

        var hasIngredient = ingredient != null;
        var sourcesButton = _sourcesButton != null ? _sourcesButton : _graphButton;

        BindButton(sourcesButton, RequestSources, hasIngredient);
        BindButton(_makesButton, RequestMakes, hasIngredient);
        SetActionButtonsVisible(hasIngredient, hasIngredient);
    }

    public void SetSelected(bool selected)
    {
        if (_background == null)
            return;

        var color = GetBiomeColor(_ingredient);
        _background.color = selected ? Color.Lerp(color, Color.white, 0.28f) : color;
        _background.color = new Color(_background.color.r, _background.color.g, _background.color.b, selected ? 0.82f : color.a);
    }

    public void SetActionButtonsVisible(bool sourcesVisible, bool makesVisible)
    {
        _sourcesAvailable = sourcesVisible && _ingredient != null;
        _makesAvailable = makesVisible && _ingredient != null;
        var sourcesButton = _sourcesButton != null ? _sourcesButton : _graphButton;

        if (sourcesButton != null)
            sourcesButton.gameObject.SetActive(_sourcesAvailable);

        if (_makesButton != null)
            _makesButton.gameObject.SetActive(_makesAvailable);

        ApplyButtonLayout();
    }

    private void OnDestroy()
    {
        UnbindButton(_sourcesButton, RequestSources);
        UnbindButton(_makesButton, RequestMakes);
        UnbindButton(_graphButton, RequestSources);
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action, bool active)
    {
        if (button == null)
            return;

        button.gameObject.SetActive(active);
        button.onClick.RemoveListener(action);

        if (active)
            button.onClick.AddListener(action);
    }

    private static void UnbindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.RemoveListener(action);
    }

    private void ApplyButtonLayout()
    {
        var sourcesButton = _sourcesButton != null ? _sourcesButton : _graphButton;

        if (sourcesButton == null || _makesButton == null)
            return;

        if (sourcesButton.transform is not RectTransform sourcesRect ||
            _makesButton.transform is not RectTransform makesRect)
            return;

        CacheButtonLayout(sourcesRect, makesRect);

        sourcesRect.anchoredPosition = _sourcesButtonPosition;
        makesRect.anchoredPosition = _sourcesAvailable ? _makesButtonPosition : _sourcesButtonPosition;
    }

    private void CacheButtonLayout(RectTransform sourcesRect, RectTransform makesRect)
    {
        if (_buttonLayoutCached)
            return;

        _sourcesButtonPosition = sourcesRect.anchoredPosition;
        _makesButtonPosition = makesRect.anchoredPosition;
        _buttonLayoutCached = true;
    }

    private void RequestSources()
    {
        if (_ingredient == null || !_sourcesAvailable)
            return;

        _onActionRequested?.Invoke(_ingredient, BackpackRecipeIngredientAction.Sources);
    }

    private void RequestMakes()
    {
        if (_ingredient == null || !_makesAvailable)
            return;

        _onActionRequested?.Invoke(_ingredient, BackpackRecipeIngredientAction.Makes);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_ingredient == null)
            return;

        if (_sourcesAvailable)
            _onActionRequested?.Invoke(_ingredient, BackpackRecipeIngredientAction.Sources);
    }

    private static Color GetBiomeColor(CMSContent ingredient)
    {
        if (ingredient == null || !ingredient.TryGet<IngredientData>(out var data))
            return new Color(0.15686275f, 0.23529413f, 0.32941177f, 0.392f);

        switch (data.BiomeType)
        {
            case BiomeType.Purple:
                return new Color(0.42f, 0.22f, 0.68f, 0.58f);
            case BiomeType.Yellow:
                return new Color(0.92f, 0.78f, 0.24f, 0.58f);
            case BiomeType.Red:
                return new Color(0.78f, 0.18f, 0.14f, 0.58f);
            default:
                return new Color(0.15686275f, 0.23529413f, 0.32941177f, 0.392f);
        }
    }
}
