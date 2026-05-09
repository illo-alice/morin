using UnityEngine;

[DisallowMultipleComponent]
public class SpiritFurnace : MonoBehaviour
{
    [SerializeField] private EnergyStructureInfo _info;
    [SerializeField] private ColliderBehaviour _catchZone;

    private void Awake()
    {
        if (_info == null)
            _info = GetComponentInParent<EnergyStructureInfo>();

        if (_info == null)
            _info = GetComponentInChildren<EnergyStructureInfo>(true);
    }

    private void OnEnable()
    {
        if (_catchZone != null)
            _catchZone.OnTriggerEntered.AddListener(OnCatchZoneEntered);
    }

    private void OnDisable()
    {
        if (_catchZone != null)
            _catchZone.OnTriggerEntered.RemoveListener(OnCatchZoneEntered);
    }

    private void OnCatchZoneEntered(Collider other)
    {
        if (!TryGetSpirit(other, out var spirit))
            return;

        if (!TryPayFurnacePrice())
            return;

        var spiritType = spirit.SpiritType;
        spirit.RemoveFromPersistence();

        StructureGoalEventBus.RaiseSpiritBurned(new SpiritStructureGoalEvent(
            _info != null ? _info.StructureId : -1,
            StructureTypeIds.Furnace,
            spiritType
        ));

        Destroy(spirit.gameObject);
    }

    private static bool TryGetSpirit(Collider other, out SpiritNpc spirit)
    {
        spirit = other != null ? other.GetComponentInParent<SpiritNpc>() : null;
        return spirit != null;
    }

    private bool TryPayFurnacePrice()
    {
        if (_info == null)
        {
            Debug.LogWarning($"{nameof(SpiritFurnace)} cannot burn spirit without {nameof(EnergyStructureInfo)}.", this);
            return false;
        }

        if (!G.TryGet<IEnergyService>(out var energyService))
        {
            Debug.LogWarning($"{nameof(SpiritFurnace)} cannot burn spirit because {nameof(IEnergyService)} is missing.", this);
            return false;
        }

        return energyService.TryConsumeEnergy(_info.RegionId, _info.PricePerSpirit);
    }
}
