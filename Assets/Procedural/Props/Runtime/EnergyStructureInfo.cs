using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class EnergyStructureInfo : MonoBehaviour
{
    [SerializeField] private PropType _structureType = PropType.Furnace;
    [SerializeField] private TMP_Text _infoText;
    [SerializeField] private string _displayName;
    [SerializeField] private int _structureId = -1;
    [SerializeField] private int _regionId = int.MinValue;
    [SerializeField] private EnergyVector _pricePerSpirit;
    [SerializeField] private bool _useDeterministicPrice = true;

    public PropType StructureType => _structureType;
    public int StructureId => ResolveStructureId();
    public int RegionId => ResolveRegionId();
    public EnergyVector PricePerSpirit => ResolvePrice();

    private void Awake()
    {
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
        if (_infoText == null)
            return;

        _infoText.text = BuildText();
    }

    public string BuildText()
    {
        var title = string.IsNullOrWhiteSpace(_displayName)
            ? _structureType.ToString().ToLowerInvariant()
            : _displayName;

        if (_structureType == PropType.Funnel)
            return $"{title}\nregion: {ResolveRegionId()}";

        var price = ResolvePrice();
        var priceLabel = _structureType == PropType.Cage
            ? "price"
            : "price";
        var unitLabel = _structureType == PropType.Cage
            ? "per spirit second"
            : "per spirit";

        return $"{title}\n{priceLabel}: {FormatEnergy(price)} {unitLabel}";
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
        if (!_useDeterministicPrice)
            return _pricePerSpirit;

        var id = ResolveStructureId();

        if (_structureType == PropType.Furnace)
            return StructureEnergyCostUtil.GetFurnaceEnergyCostPerSpirit(id);

        if (_structureType == PropType.Cage)
            return StructureEnergyCostUtil.GetCageEnergyCostPerSpiritSecond(id);

        return _pricePerSpirit;
    }

    public static string FormatEnergy(EnergyVector energy)
    {
        return $"{energy.Vibe:0.00} vibe {energy.Electric:0.00} electric {energy.Smile:0.00} smile";
    }

    private int CreateFallbackStructureId()
    {
        var position = transform.position;
        return RandomUtil.Hash(
            Mathf.RoundToInt(position.x * 100f),
            Mathf.RoundToInt(position.y * 100f),
            Mathf.RoundToInt(position.z * 100f),
            (int)_structureType,
            1301
        ) & int.MaxValue;
    }
}
