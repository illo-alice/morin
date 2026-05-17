using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using LiquidVolumeFX;
using UnityEngine;
using UnityEngine.Events;

public class EnergyTube : MonoBehaviour, IInteractable, IPropDeltaHandler
{
    private const int MaxLoadedItemResolveFrames = 600;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private RecipeGenerator _recipeGenerator;
    [SerializeField] private EnergyCollectionPanel _collectionPanel;
    [SerializeField] private Building _building;
    [SerializeField] private Transform _loadedIngredientVisualRoot;
    [SerializeField] private bool _requireHeldVisual = true;
    [SerializeField] private bool _consumeInventoryItem = true;
    [SerializeField] private Vector3 _pourEulerAngles = new(180f, 0f, 0f);
    [SerializeField, Min(0f)] private float _tiltDuration = 0.45f;
    [SerializeField, Min(0f)] private float _pourDuration = 1.2f;
    [SerializeField, Min(0f)] private float _despawnDelay = 0.15f;
    [SerializeField] private EnergyTubeIngredientLoadedEvent _onIngredientLoaded;

    private readonly List<CMSContent> _loadedItems = new();
    private Coroutine _restoreLoadedItemsRoutine;
    private bool _isAnimatingLoad;
    private bool _houseEnergyCompleted;

    public readonly UnityEvent<bool> OnIngredientLoaded = new();
    public readonly UnityEvent OnHouseEnergyCompleted = new();

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        _collectionPanel.CollectionStarted += OnCollectionStarted;
    }

    private void OnDisable()
    {
        _collectionPanel.CollectionStarted -= OnCollectionStarted;
    }

    public bool TryLoad(CMSContent ingredient)
    {
        if (!_collectionPanel.CollectionStartedState ||
            ingredient == null ||
            !ingredient.TryGet<IngredientData>(out var ingredientData))
            return false;

        var requiredIngredientCount = _collectionPanel.RequiredIngredientCount;

        if (requiredIngredientCount > 0 && _loadedItems.Count >= requiredIngredientCount)
            return false;

        var expectedIngredient = GetNextExpectedIngredient();

        if (expectedIngredient == null)
        {
            Debug.LogWarning($"{nameof(EnergyTube)} cannot load ingredient: next recipe ingredient is missing.", this);
            return false;
        }

        if (expectedIngredient.Id != ingredient.Id)
        {
            Debug.Log(
                $"{nameof(EnergyTube)} ignored wrong ingredient. Expected {GetContentName(expectedIngredient)}, got {GetContentName(ingredient)}.",
                this);
            return false;
        }

        _loadedItems.Add(ingredient);
        _collectionPanel.SetProgress(_loadedItems.Count, requiredIngredientCount);
        UpdateNextIngredientHint();

        if (requiredIngredientCount > 0 && _loadedItems.Count >= requiredIngredientCount)
        {
            var matchesRecipe = CheckCollectedRecipe();

            if (matchesRecipe)
                AddBuildingEnergy();

            CompleteCollection();
        }

        return true;
    }

    public void Interact()
    {
        if (_isAnimatingLoad)
            return;

        if (!TryGetSelectedIngredient(out var ingredient))
            return;

        if (!CanAcceptCollectionIngredient(ingredient))
            return;

        var loadedView = default(GameObject);
        var heldIngredientView = InventoryHeldIngredientView.Instance;

        if (heldIngredientView != null)
        {
            heldIngredientView.TryDetachCurrentIngredientView(
                ingredient,
                GetLoadedIngredientVisualRoot(),
                out loadedView
            );
        }

        if (_requireHeldVisual && loadedView == null)
            return;

        if (_consumeInventoryItem && !TryConsumeSelectedIngredient(ingredient))
        {
            if (loadedView != null)
                Destroy(loadedView);

            return;
        }

        var loadedIntoCollection = TryLoad(ingredient);
        PlayLoadAnimation(loadedView, ingredient, loadedIntoCollection);
    }

    private void PlayLoadAnimation(GameObject loadedView, CMSContent ingredient, bool countedAsRecipeLoad)
    {
        if (loadedView == null)
            return;

        var visualRoot = GetLoadedIngredientVisualRoot();
        loadedView.transform.localPosition = Vector3.zero;
        loadedView.transform.localRotation = Quaternion.identity;
        loadedView.transform.localScale = Vector3.one;

        var particles = loadedView.GetComponentsInChildren<ParticleSystem>(true);
        var liquidVolume = loadedView.GetComponentInChildren<LiquidVolume>(true);
        var startRotation = visualRoot.localRotation;
        var targetRotation = startRotation * Quaternion.Euler(_pourEulerAngles);

        ConfigurePourParticles(particles, ingredient);

        _isAnimatingLoad = true;
        visualRoot.DOKill();

        var sequence = DOTween.Sequence()
            .SetTarget(visualRoot)
            .Append(visualRoot.DOLocalRotateQuaternion(targetRotation, _tiltDuration).SetEase(Ease.InOutSine));

        sequence.AppendCallback(() =>
        {
            PlayParticles(particles);
        });

        if (liquidVolume != null)
        {
            sequence.Append(DOTween.To(
                () => liquidVolume.level,
                value => liquidVolume.level = value,
                0f,
                _pourDuration
            ).SetEase(Ease.Linear));
        }
        else
        {
            sequence.AppendInterval(_pourDuration);
        }

        sequence.AppendCallback(() =>
        {
            StopParticles(particles);
        });

        if (_despawnDelay > 0f)
            sequence.AppendInterval(_despawnDelay);

        if (countedAsRecipeLoad)
            sequence.AppendCallback(() => _onIngredientLoaded?.Invoke(loadedView, ingredient));

        sequence.AppendCallback(() =>
        {
            if (loadedView != null)
                Destroy(loadedView);
        });
        
        sequence.AppendCallback(() => visualRoot.localRotation = startRotation);
        sequence.OnComplete(() => _isAnimatingLoad = false);
        sequence.AppendCallback(() => OnIngredientLoaded.Invoke(countedAsRecipeLoad));
        sequence.OnKill(() => _isAnimatingLoad = false);
    }

    private static void ConfigurePourParticles(ParticleSystem[] particles, CMSContent ingredient)
    {
        if (particles == null || particles.Length == 0)
            return;

        var data = ingredient != null ? ingredient.Get<IngredientData>() : null;
        var color = data != null ? data.LiquidColor : Color.white;
        color.a = Mathf.Max(0.65f, color.a);

        for (var i = 0; i < particles.Length; i++)
        {
            var particleSystem = particles[i];

            if (particleSystem == null)
                continue;

            var main = particleSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.maxParticles = Mathf.Min(main.maxParticles, 120);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);

            var emission = particleSystem.emission;
            emission.rateOverTime = 24f;

            var colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = false;

            ApplyParticleRendererColor(particleSystem, color);
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
        }
    }

    private static void ApplyParticleRendererColor(ParticleSystem particleSystem, Color color)
    {
        var renderer = particleSystem.GetComponent<ParticleSystemRenderer>();

        if (renderer == null || renderer.sharedMaterial == null)
            return;

        var material = renderer.material;

        SetMaterialColor(material, BaseColorId, color);
        SetMaterialColor(material, ColorId, color);
        SetMaterialColor(material, TintColorId, color);
        SetMaterialColor(material, EmissionColorId, color);

        var propertyBlock = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(propertyBlock);
        SetPropertyBlockColor(material, propertyBlock, BaseColorId, color);
        SetPropertyBlockColor(material, propertyBlock, ColorId, color);
        SetPropertyBlockColor(material, propertyBlock, TintColorId, color);
        SetPropertyBlockColor(material, propertyBlock, EmissionColorId, color);
        renderer.SetPropertyBlock(propertyBlock);
    }

    private static void SetMaterialColor(Material material, int propertyId, Color color)
    {
        if (material != null && material.HasProperty(propertyId))
            material.SetColor(propertyId, color);
    }

    private static void SetPropertyBlockColor(Material material, MaterialPropertyBlock propertyBlock, int propertyId, Color color)
    {
        if (material != null && propertyBlock != null && material.HasProperty(propertyId))
            propertyBlock.SetColor(propertyId, color);
    }

    private static void PlayParticles(ParticleSystem[] particles)
    {
        if (particles == null)
            return;

        for (var i = 0; i < particles.Length; i++)
        {
            if (particles[i] != null)
                particles[i].Play(true);
        }
    }

    private static void StopParticles(ParticleSystem[] particles)
    {
        if (particles == null)
            return;

        for (var i = 0; i < particles.Length; i++)
        {
            if (particles[i] != null)
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private Transform GetLoadedIngredientVisualRoot()
    {
        return _loadedIngredientVisualRoot != null ? _loadedIngredientVisualRoot : transform;
    }

    private void ResolveReferences()
    {
        if (_collectionPanel == null)
            _collectionPanel = GetComponentInChildren<EnergyCollectionPanel>(true);

        if (_recipeGenerator == null)
            _recipeGenerator = GetComponentInParent<RecipeGenerator>(true);

        if (_building == null)
            _building = GetComponentInParent<Building>(true);

        if (_recipeGenerator == null && _building != null)
            _recipeGenerator = _building.GetComponentInChildren<RecipeGenerator>(true);
    }

    private void OnCollectionStarted(Recipe.Key key, int requiredIngredientCount)
    {
        _loadedItems.Clear();
        _collectionPanel.SetProgress(0f);
        UpdateNextIngredientHint();
    }

    private bool CanAcceptCollectionIngredient(CMSContent ingredient)
    {
        if (ingredient == null)
            return false;

        if (!_collectionPanel.CollectionStartedState)
            return false;

        var requiredIngredientCount = _collectionPanel.RequiredIngredientCount;
        return requiredIngredientCount <= 0 || _loadedItems.Count < requiredIngredientCount;
    }

    private bool CheckCollectedRecipe()
    {
        var recipe = _recipeGenerator != null ? _recipeGenerator.Get(_collectionPanel.SelectedKey) : null;

        if (recipe == null || recipe.items == null)
        {
            Debug.LogWarning($"{nameof(EnergyTube)} cannot check collection: recipe is missing.", this);
            return false;
        }

        var matchesRecipe = recipe.items.Count == _loadedItems.Count;

        if (matchesRecipe)
        {
            for (var i = 0; i < recipe.items.Count; i++)
            {
                var expected = recipe.items[i];
                var loaded = _loadedItems[i];

                if (expected == null || loaded == null || expected.Id != loaded.Id)
                {
                    matchesRecipe = false;
                    break;
                }
            }
        }

        Debug.Log(matchesRecipe
            ? $"{nameof(EnergyTube)} collection matches the selected recipe."
            : $"{nameof(EnergyTube)} collection does not match the selected recipe.",
            this);

        return matchesRecipe;
    }

    private void AddBuildingEnergy()
    {
        if (_building == null || _building.Data == null)
        {
            Debug.LogWarning($"{nameof(EnergyTube)} cannot add energy: building data is missing.", this);
            return;
        }

        var registry = EnergyRegistry.Instance;

        if (registry == null)
        {
            Debug.LogWarning($"{nameof(EnergyTube)} cannot add energy: {nameof(EnergyRegistry)} is missing.", this);
            return;
        }

        var data = _building.Data;

        if (registry.AddEnergyCents(data.biomeRegionId, data.baseEnergyType, 100))
        {
            Debug.Log(
                $"{nameof(EnergyTube)} added 1 {data.baseEnergyType} energy to region {data.biomeRegionId}.",
                this);
        }
    }

    private void CompleteCollection()
    {
        _collectionPanel.CompleteCollection();

        if (!_houseEnergyCompleted && _collectionPanel.HasCompletedAllCollections)
        {
            _houseEnergyCompleted = true;
            OnHouseEnergyCompleted.Invoke();
        }
    }

    private void UpdateNextIngredientHint()
    {
        _collectionPanel.SetNextIngredient(CanShowNextIngredient() ? GetNextExpectedIngredient() : null);
    }

    private bool CanShowNextIngredient()
    {
        return _collectionPanel != null &&
               _collectionPanel.CollectionStartedState &&
               !_collectionPanel.HasCompletedAllCollections;
    }

    private CMSContent GetNextExpectedIngredient()
    {
        var recipe = _recipeGenerator != null ? _recipeGenerator.Get(_collectionPanel.SelectedKey) : null;
        var nextIndex = _loadedItems.Count;

        return recipe != null &&
               recipe.items != null &&
               nextIndex >= 0 &&
               nextIndex < recipe.items.Count
            ? recipe.items[nextIndex]
            : null;
    }

    private static bool TryGetSelectedIngredient(out CMSContent ingredient)
    {
        ingredient = null;
        var inventory = InventoryManager.Instance;

        if (inventory == null || !inventory.TryGetSelectedItemContent(out var itemData))
            return false;

        ingredient = itemData;
        return ingredient != null && ingredient.Has<IngredientData>();
    }

    private static bool TryConsumeSelectedIngredient(CMSContent expectedIngredient)
    {
        var inventory = InventoryManager.Instance;

        if (inventory == null || expectedIngredient == null)
            return false;

        if (!inventory.TryUseSelectedItem(out var usedItem))
            return false;

        return usedItem != null && usedItem.Id == expectedIngredient.Id;
    }

    private static string GetContentName(CMSContent content)
    {
        if (content == null)
            return "null";

        return content.TryGet<IContentDisplayFeature>(out var display) &&
               !string.IsNullOrWhiteSpace(display.DisplayName)
            ? display.DisplayName
            : content.Id;
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        var delta = new Delta
        {
            loadedItemIds = new List<string>(),
            houseEnergyCompleted = _houseEnergyCompleted,
            hasCollectionPanelState = _collectionPanel != null,
            collectionPanel = _collectionPanel != null ? _collectionPanel.CaptureDeltaData() : default
        };

        foreach (var ingredient in _loadedItems)
        {
            if (ingredient != null)
                delta.loadedItemIds.Add(ingredient.Id);
        }

        deltaJson = JsonUtility.ToJson(delta);
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        if (string.IsNullOrEmpty(deltaJson))
            return;

        var delta = JsonUtility.FromJson<Delta>(deltaJson);

        _houseEnergyCompleted = delta.houseEnergyCompleted;

        if (delta.hasCollectionPanelState && _collectionPanel != null)
            _collectionPanel.ApplyDeltaData(delta.collectionPanel);

        RestoreLoadedItems(delta.loadedItemIds);
    }

    private void RestoreLoadedItems(List<string> loadedItemIds)
    {
        if (_restoreLoadedItemsRoutine != null)
            StopCoroutine(_restoreLoadedItemsRoutine);

        _restoreLoadedItemsRoutine = StartCoroutine(RestoreLoadedItemsWhenReady(loadedItemIds));
    }

    private IEnumerator RestoreLoadedItemsWhenReady(List<string> loadedItemIds)
    {
        _loadedItems.Clear();

        if (loadedItemIds == null || loadedItemIds.Count == 0)
        {
            yield return WaitForRecipeReady();
            RefreshCollectionView();
            _restoreLoadedItemsRoutine = null;
            yield break;
        }

        var frameCount = 0;

        while (!TryResolveLoadedItems(loadedItemIds, false) && frameCount < MaxLoadedItemResolveFrames)
        {
            frameCount++;
            yield return null;
        }

        if (frameCount >= MaxLoadedItemResolveFrames)
            TryResolveLoadedItems(loadedItemIds, true);

        yield return WaitForRecipeReady();
        RefreshCollectionView();
        _restoreLoadedItemsRoutine = null;
    }

    private IEnumerator WaitForRecipeReady()
    {
        var frameCount = 0;

        while (!IsRecipeReadyForCurrentSelection() && frameCount < MaxLoadedItemResolveFrames)
        {
            frameCount++;
            yield return null;
        }
    }

    private bool IsRecipeReadyForCurrentSelection()
    {
        ResolveReferences();

        if (_collectionPanel == null || !_collectionPanel.CollectionStartedState)
            return true;

        return _recipeGenerator != null && _recipeGenerator.HasCompleteRecipe(_collectionPanel.SelectedKey);
    }

    private bool TryResolveLoadedItems(List<string> loadedItemIds, bool allowPartial)
    {
        var resolvedItems = new List<CMSContent>(loadedItemIds.Count);

        for (var i = 0; i < loadedItemIds.Count; i++)
        {
            var id = loadedItemIds[i];

            if (!IngredientContent.TryGet(id, out var ingredient, out _))
            {
                if (allowPartial)
                    continue;

                return false;
            }

            resolvedItems.Add(ingredient);
        }

        _loadedItems.Clear();
        _loadedItems.AddRange(resolvedItems);
        return true;
    }

    private void RefreshCollectionView()
    {
        _collectionPanel.SetProgress(_loadedItems.Count, _collectionPanel.RequiredIngredientCount);
        UpdateNextIngredientHint();
    }
    
    [Serializable]
    public class Delta
    {
        public List<string> loadedItemIds;
        public bool houseEnergyCompleted;
        public bool hasCollectionPanelState;
        public EnergyCollectionPanel.Delta collectionPanel;
    }
}

[Serializable]
public class EnergyTubeIngredientLoadedEvent : UnityEvent<GameObject, CMSContent>
{
}
