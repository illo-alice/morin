using System;

public static class StructureGoalEventBus
{
    public static event Action<SpiritStructureGoalEvent> SpiritBurned;
    public static event Action<SpiritHeldStructureGoalEvent> SpiritHeld;
    public static event Action<EnergyConsumedStructureGoalEvent> EnergyConsumed;

    public static void RaiseSpiritBurned(SpiritStructureGoalEvent eventData)
    {
        SpiritBurned?.Invoke(eventData);
    }

    public static void RaiseSpiritHeld(SpiritHeldStructureGoalEvent eventData)
    {
        SpiritHeld?.Invoke(eventData);
    }

    public static void RaiseEnergyConsumed(EnergyConsumedStructureGoalEvent eventData)
    {
        EnergyConsumed?.Invoke(eventData);
    }
}

public readonly struct SpiritStructureGoalEvent
{
    public SpiritStructureGoalEvent(int structureId, PropType structureType, SpiritType spiritType)
    {
        StructureId = structureId;
        StructureType = structureType;
        SpiritType = spiritType;
    }

    public int StructureId { get; }
    public PropType StructureType { get; }
    public SpiritType SpiritType { get; }
}

public readonly struct SpiritHeldStructureGoalEvent
{
    public SpiritHeldStructureGoalEvent(int structureId, SpiritType spiritType, float holdSeconds)
    {
        StructureId = structureId;
        SpiritType = spiritType;
        HoldSeconds = holdSeconds;
    }

    public int StructureId { get; }
    public SpiritType SpiritType { get; }
    public float HoldSeconds { get; }
}

public readonly struct EnergyConsumedStructureGoalEvent
{
    public EnergyConsumedStructureGoalEvent(int structureId, int regionId, EnergyType energyType, float amount)
    {
        StructureId = structureId;
        RegionId = regionId;
        EnergyType = energyType;
        Amount = amount;
    }

    public int StructureId { get; }
    public int RegionId { get; }
    public EnergyType EnergyType { get; }
    public float Amount { get; }
}
