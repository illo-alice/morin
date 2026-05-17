using System;
using UnityEngine;

public class Ingredient : MonoBehaviour, IHasItemContent, IInteractable, IWorldObjectStateHandler
{
    [SerializeField] private IngredientFlaskHolder _flaskHolder;

    private CMSContent _content;
    
    private int _count = 1;
    
    public CMSContent ItemContent => _content;
    public IngredientData Data => _content != null ? _content.Get<IngredientData>() : null;

    private void Reset()
    {
        _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    private void Awake()
    {
        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();
    }

    public void Initialize(CMSContent content, int count = 1)
    {
        _content = content;
        _count = Mathf.Max(1, count);
    }

    public void Interact()
    {
        if (InventoryManager.Instance.AddItem(_content, _count, out var addedCount))
        {
            _count -= addedCount;

            if (_count <= 0)
            {
                var persistent = GetComponent<PersistentWorldObject>();

                if (persistent != null)
                    persistent.RemoveFromPersistence();

                Destroy(gameObject);
            }
        }
    }

    public bool TryCaptureState(out string stateJson)
    {
        if (_content == null)
        {
            stateJson = null;
            return false;
        }

        stateJson = JsonUtility.ToJson(new IngredientState
        {
            ingredientId = _content.Id,
            count = _count,
            snapshot = IngredientSaveData.Capture(Data)
        });
        return true;
    }

    public void ApplyState(string stateJson)
    {
        if (string.IsNullOrEmpty(stateJson))
            return;

        var state = JsonUtility.FromJson<IngredientState>(stateJson);

        if (!IngredientSaveUtility.TryResolveContent(state.ingredientId, state.snapshot, out var content, out var data))
            return;

        Initialize(content, state.count);

        if (_flaskHolder == null)
            _flaskHolder = GetComponent<IngredientFlaskHolder>();

        if (_flaskHolder != null)
            _flaskHolder.ApplyVisual(data);
    }

    [System.Serializable]
    private struct IngredientState
    {
        public string ingredientId;
        public int count;
        public IngredientSaveData snapshot;
    }
}

[Serializable]
public sealed class IngredientSaveData
{
    public int stableId;
    public string displayName;
    public string description;
    public int maxCountInSlot;
    public BiomeType biomeType;
    public int flaskPrefabIndex;
    public float liquidLevel;
    public float liquidDensity;
    public Color liquidColor;
    public Color liquidColor2;
    public Color rimColor;
    public Color murkColor;
    public float murkiness;
    public float scale;
    public float viscosity;
    public float bubblesOpacity;
    public float chanceToChooseCrash;
    public float chanceToChooseCollect;
    public float chanceToCrash;
    public float chanceToCollect;

    public static IngredientSaveData Capture(IngredientData data)
    {
        if (data == null)
            return null;

        return new IngredientSaveData
        {
            stableId = data.StableId,
            displayName = data.DisplayName,
            description = data.Description,
            maxCountInSlot = data.MaxCountInSlot,
            biomeType = data.BiomeType,
            flaskPrefabIndex = data.FlaskPrefabIndex,
            liquidLevel = data.LiquidLevel,
            liquidDensity = data.LiquidDensity,
            liquidColor = data.LiquidColor,
            liquidColor2 = data.LiquidColor2,
            rimColor = data.RimColor,
            murkColor = data.MurkColor,
            murkiness = data.Murkiness,
            scale = data.Scale,
            viscosity = data.Viscosity,
            bubblesOpacity = data.BubblesOpacity,
            chanceToChooseCrash = data.ChanceToChooseCrash,
            chanceToChooseCollect = data.ChanceToChooseCollect,
            chanceToCrash = data.ChanceToCrash,
            chanceToCollect = data.ChanceToCollect
        };
    }

    public IngredientData ToIngredientData(Sprite inventoryIcon = null)
    {
        return new IngredientData
        {
            StableId = stableId,
            DisplayName = displayName,
            Description = description,
            InventoryIcon = inventoryIcon,
            MaxCountInSlot = Mathf.Max(1, maxCountInSlot),
            BiomeType = biomeType,
            FlaskPrefabIndex = flaskPrefabIndex,
            LiquidLevel = liquidLevel,
            LiquidDensity = liquidDensity,
            LiquidColor = liquidColor,
            LiquidColor2 = liquidColor2,
            RimColor = rimColor,
            MurkColor = murkColor,
            Murkiness = murkiness,
            Scale = scale,
            Viscosity = viscosity,
            BubblesOpacity = bubblesOpacity,
            ChanceToChooseCrash = chanceToChooseCrash,
            ChanceToChooseCollect = chanceToChooseCollect,
            ChanceToCrash = chanceToCrash,
            ChanceToCollect = chanceToCollect
        };
    }
}

public static class IngredientSaveUtility
{
    public static bool TryCapture(CMSContent content, out IngredientSaveData snapshot)
    {
        snapshot = null;
        return content != null &&
               content.TryGet<IngredientData>(out var data) &&
               (snapshot = IngredientSaveData.Capture(data)) != null;
    }

    public static bool TryResolveContent(string contentId, IngredientSaveData snapshot, out CMSContent content, out IngredientData data)
    {
        content = null;
        data = null;

        if (string.IsNullOrWhiteSpace(contentId))
            return false;

        SpriteFromExisting(contentId, out var inventoryIcon);

        if (CMS.TryGet(contentId, out content))
        {
            content.TryGet(out data);
            return true;
        }

        if (snapshot != null)
        {
            data = snapshot.ToIngredientData(inventoryIcon);
            content = new CMSContent(contentId, new ICMSFeature[] { data });
            CMS.RegisterRuntime(content);
            return true;
        }

        return IngredientContent.TryGet(contentId, out content, out data);
    }

    private static void SpriteFromExisting(string contentId, out Sprite inventoryIcon)
    {
        inventoryIcon = null;

        if (CMS.TryGet(contentId, out var existing) &&
            existing.TryGet<IInventoryIconFeature>(out var iconFeature))
        {
            inventoryIcon = iconFeature.InventoryIcon;
        }
    }
}
