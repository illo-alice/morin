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
    [SerializeField, TextArea(4, 10)] private string _buildingData;

    private BuildingData _data;
    private ChunkData _chunkData;
    private bool _booted;

    public BuildingData Data => _data;
    public ProceduralPropInstanceId ProceduralPropInstanceId => _proceduralPropInstanceId;
    public bool IsBooted => _booted;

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
        UpdateDataPreview();
        BootChildren();
    }

    private void UpdateDataPreview()
    {
        if (_data == null)
        {
            _buildingData = string.Empty;
            return;
        }

        _buildingData =
            $"Stable Id: {_data.stableId}\n" +
            $"Biome: {_data.biomeType}\n" +
            $"Mob Type: {_data.mobType}\n" +
            $"Mob Level: {_data.mobLevel}\n" +
            $"Base Energy: {_data.baseEnergyType}\n" +
            $"Spirit: {_data.spiritType}\n" +
            $"Energy Count: {_data.energyCount}\n" +
            $"Biome Region Id: {_data.biomeRegionId}\n" +
            $"Position: {_data.position}";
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
