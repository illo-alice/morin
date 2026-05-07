using System;
using UnityEngine;

public class MobLevelVisual : MonoBehaviour, IBuildingBootable
{
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private Material _weak;
    [SerializeField] private Material _normal;
    [SerializeField] private Material _strong;
    [SerializeField] private int _sequenceNumber;

    public int SequenceNumber => _sequenceNumber;
    public void Boot(Building building)
    {
        var material = building.Data.mobLevel switch
        {
            MobLevel.Weak => _weak,
            MobLevel.Normal => _normal,
            MobLevel.Strong => _strong,
            _ => null,
        };
        
        _meshRenderer.material = material;
    }
}
