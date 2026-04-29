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
    private ChunkData _chunkData;
    private bool _booted;

    public BuildingData Data => _data;
    public ProceduralPropInstanceId ProceduralPropInstanceId => _proceduralPropInstanceId;

    public void Initialize(ChunkData chunkData)
    {
        _chunkData = chunkData;
        TryBoot();
    }

    private void Start()
    {
        TryBoot();
    }

    private void TryBoot()
    {
        if (_booted)
            return;

        if (_proceduralPropInstanceId == null)
            _proceduralPropInstanceId = GetComponent<ProceduralPropInstanceId>();

        if (_proceduralPropInstanceId == null || _chunkData == null)
            return;

        if (!_chunkData.TryGetBuildingByStableId(_proceduralPropInstanceId.StableId, out _data))
        {
            Debug.LogWarning(
                $"{nameof(Building)} could not find building data for stable id {_proceduralPropInstanceId.StableId} " +
                $"in chunk {_chunkData.index}.",
                this);
            return;
        }

        _booted = true;
        BootChildren();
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
