using UnityEngine;

[DisallowMultipleComponent]
public class StructureEnergyWallet : MonoBehaviour, IStructureRuntimeModule
{
    [SerializeField] private bool _useStructureRegion = true;
    [SerializeField] private int _regionId = int.MinValue;

    public int RegionId => _regionId;
    private IEnergyService EnergyService => G.Get<IEnergyService>();

    public void Initialize(StructureContext context)
    {
        if (_useStructureRegion)
            _regionId = context.RegionId;
    }

    public EnergyVector GetEnergy()
    {
        var service = EnergyService;
        return service != null ? service.GetEnergy(_regionId) : default;
    }

    public bool TryConsume(EnergyVector cost)
    {
        var service = EnergyService;
        return service != null && service.TryConsumeEnergy(_regionId, cost);
    }

    public bool TryConsumeCents(EnergyType energyType, int cents)
    {
        var service = EnergyService;
        return service != null && service.TryConsumeEnergyCents(_regionId, energyType, cents);
    }

    public bool AddCents(EnergyType energyType, int cents)
    {
        var service = EnergyService;
        return service != null && service.AddEnergyCents(_regionId, energyType, cents);
    }
}
