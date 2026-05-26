using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class EnergyStructureInfo : MonoBehaviour, IStructureRuntimeModule
{
    [SerializeField] private StructureTypeFeature _type;
    [SerializeField] private string _typeId = StructureTypeIds.Furnace;
    [SerializeField] private TMP_Text _infoText;
    [SerializeField] private string _displayName;
    [SerializeField] private int _structureId = -1;
    [SerializeField] private int _regionId = int.MinValue;
    [SerializeField] private EnergyVector _pricePerSpirit;

    public CMSContent Content { get; private set; }
    public StructureTypeFeature Type => _type;
    public string TypeId => ResolveTypeId();
    public int StructureId => ResolveStructureId();
    public int RegionId => ResolveRegionId();
    public EnergyVector PricePerSpirit => ResolvePrice();

    private void Awake()
    {
        EnsureInfoText();
        Refresh();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        Refresh();
    }

    public void Refresh()
    {
        EnsureInfoText();

        if (_infoText == null)
            return;

        _infoText.text = BuildText();
    }

    public void Initialize(StructureContext context)
    {
        Content = context.Content;
        EnsureInfoText();

        if (context.StableId >= 0)
            _structureId = context.StableId;

        if (context.RegionId != int.MinValue)
            _regionId = context.RegionId;

        _type = context.Type;
        _typeId = context.TypeId;
        Refresh();
    }

    public string BuildText()
    {
        var title = Content != null
            ? GetContentName(Content)
            : string.IsNullOrWhiteSpace(_displayName)
            ? ResolveTypeId()
            : _displayName;

        var typeId = ResolveTypeId();

        if (HasFeature<FunnelFeature>())
            return GameLocalization.IsRussian
                ? $"{title}\nрегион: {ResolveRegionId()}"
                : $"{title}\nregion: {ResolveRegionId()}";

        var price = ResolvePrice();
        var unitLabel = HasFeature<CageFeature>()
            ? GameLocalization.IsRussian ? "/ дух сек" : "/ spirit sec"
            : GameLocalization.IsRussian ? "/ дух" : "/ spirit";

        return $"{title}\n{FormatEnergy(price)}\n{unitLabel}";
    }

    private int ResolveStructureId()
    {
        var instanceId = GetComponentInParent<ProceduralPropInstanceId>();
        if (instanceId == null)
            instanceId = GetComponentInChildren<ProceduralPropInstanceId>(true);

        if (instanceId != null)
        {
            _structureId = instanceId.StableId;
            return _structureId;
        }

        if (_structureId >= 0)
            return _structureId;

        _structureId = CreateFallbackStructureId();

        return _structureId;
    }

    private int ResolveRegionId()
    {
        if (_regionId != int.MinValue)
            return _regionId;

        var position = transform.position;
        _regionId = BiomeUtil.GetRegionIdByPoint(new Vector2(position.x, position.z));
        return _regionId;
    }

    private EnergyVector ResolvePrice()
    {
        var id = ResolveStructureId();

        if (HasFeature<FurnaceFeature>())
            return StructureEnergyCostUtil.GetFurnaceEnergyCostPerSpirit(id);

        if (HasFeature<CageFeature>())
            return StructureEnergyCostUtil.GetCageEnergyCostPerSpiritSecond(id);

        if (TryGetAuthoredPrice(out var authoredPrice))
            return authoredPrice;

        return default;
    }

    private bool TryGetAuthoredPrice(out EnergyVector price)
    {
        return TryGetAuthoredPrice(Content, _pricePerSpirit, out price);
    }

    public static bool TryGetAuthoredPrice(CMSContent content, EnergyVector fallback, out EnergyVector price)
    {
        var basePrice = content != null ? content.Get<StructureEnergyPriceFeature>() : null;

        if (basePrice != null && !basePrice.BasePrice.IsEmpty)
        {
            price = basePrice.BasePrice;
            return true;
        }

        if (!fallback.IsEmpty)
        {
            price = fallback;
            return true;
        }

        price = default;
        return false;
    }

    private bool HasFeature<TFeature>() where TFeature : class, ICMSFeature
    {
        return Content != null && Content.Has<TFeature>();
    }

    private string ResolveTypeId()
    {
        if (_type != null)
            return _type.TypeId;

        return string.IsNullOrWhiteSpace(_typeId) ? StructureTypeIds.Environment : _typeId;
    }

    private static string GetContentName(CMSContent content)
    {
        if (content == null)
            return string.Empty;

        return content.TryGet<IContentDisplayFeature>(out var display) &&
               !string.IsNullOrWhiteSpace(display.DisplayName)
            ? display.DisplayName
            : content.Id;
    }

    public static string FormatEnergy(EnergyVector energy)
    {
        if (energy.IsEmpty)
            return GameLocalization.IsRussian ? "0 энергии" : "0 energy";

        var parts = new System.Collections.Generic.List<string>(3);

        var vibeCents = energy.GetCents(EnergyType.Vibe);
        if (vibeCents > 0)
            parts.Add($"{EnergyVector.FormatCents(vibeCents)} {GameLocalization.Translate("vibe")}");

        var electricCents = energy.GetCents(EnergyType.Electric);
        if (electricCents > 0)
            parts.Add($"{EnergyVector.FormatCents(electricCents)} {GameLocalization.Translate("electric")}");

        var smileCents = energy.GetCents(EnergyType.Smile);
        if (smileCents > 0)
            parts.Add($"{EnergyVector.FormatCents(smileCents)} {GameLocalization.Translate("smile")}");

        return string.Join(" + ", parts);
    }

    private void EnsureInfoText()
    {
        if (_infoText != null)
            return;

        _infoText = GetComponentInChildren<TMP_Text>(true);
    }

    private int CreateFallbackStructureId()
    {
        var position = transform.position;
        return RandomUtil.Hash(
            Mathf.RoundToInt(position.x * 100f),
            Mathf.RoundToInt(position.y * 100f),
            Mathf.RoundToInt(position.z * 100f),
            RandomUtil.HashString(ResolveTypeId()),
            1301
        ) & int.MaxValue;
    }
}
