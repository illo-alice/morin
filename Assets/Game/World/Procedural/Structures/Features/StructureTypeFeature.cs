using UnityEngine;

[CreateAssetMenu(fileName = "StructureType", menuName = "Game Content/Features/Structures/Type")]
public class StructureTypeFeature : CMSFeature
{
    [SerializeField] private string _typeId = StructureTypeIds.Environment;
    [SerializeField] private bool _isStructure = true;
    [SerializeField] private Color _mapColor = Color.white;

    public string TypeId => string.IsNullOrWhiteSpace(_typeId) ? StructureTypeIds.Environment : _typeId;
    public bool IsStructure => _isStructure;
    public Color MapColor => _mapColor;
}
