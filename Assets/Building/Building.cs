using System.Linq;
using UnityEngine;

public interface IBuildingBootable
{
    int SequenceNumber { get; }
    void Boot(Building building);
}

public class Building : MonoBehaviour
{
    [SerializeField] private ProceduralPropInstanceId _proceduralPropInstanceId;

    private BuildingData _data;

    public BuildingData Data => _data;
    public ProceduralPropInstanceId ProceduralPropInstanceId => _proceduralPropInstanceId;
    
    public void Start()
    {
        if (!BuildingUtil.TryGetBuildingByStableId(
                _proceduralPropInstanceId.ChunkIndex,
                _proceduralPropInstanceId.StableId,
                out _data))
        {
            Debug.LogWarning(
                $"{nameof(Building)} could not find building data for stable id {_proceduralPropInstanceId.StableId} " +
                $"in chunk {_proceduralPropInstanceId.ChunkIndex}.",
                this);
        }
        else
        {
            BootChildren();
        }
    }

    private void BootChildren()
    {
        var bootables = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IBuildingBootable>()
            .OrderBy(bootable => bootable.SequenceNumber);

        foreach (var bootable in bootables)
            bootable.Boot(this);
    }
}
