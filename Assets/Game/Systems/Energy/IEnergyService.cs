public interface IEnergyService
{
    EnergyVector GetEnergy(int regionId);
    bool AddEnergyCents(int regionId, EnergyType energyType, int cents);
    bool TryConsumeEnergyCents(int regionId, EnergyType energyType, int cents);
    bool TryConsumeEnergy(int regionId, EnergyVector cost);
    int GetTransferCostCents(int sourceRegionId, int targetRegionId, EnergyType energyType);
    int GetTransferableAmountCents(int sourceRegionId, int targetRegionId, EnergyType energyType);
    bool TryTransferEnergy(int sourceRegionId, int targetRegionId, EnergyVector deliveredEnergy);
}
