using System;
using UnityEngine;

[Serializable]
public class PropData
{
    [SerializeField] private PropType _propType;
    [SerializeField] private BiomeType _biomeType;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private int _radius;
    [SerializeField] private float _density;
    
    public PropType PropType => _propType;
    public BiomeType BiomeType => _biomeType;
    public GameObject Prefab => _prefab;
    public int Radius => _radius;
    public float Density => _density;
    
    [HideInInspector] 
    public Vector2 position;

    [HideInInspector]
    public int stableId;

    public PropData CloneAt(Vector2 newPosition)
    {
        return CloneAt(newPosition, stableId);
    }

    public PropData CloneAt(Vector2 newPosition, int newStableId)
    {
        return new PropData
        {
            _propType = _propType,
            _biomeType = _biomeType,
            _prefab = _prefab,
            _radius = _radius,
            _density = _density,
            position = newPosition,
            stableId = newStableId,
        };
    }

    public static PropData CreateRuntime(
        PropType propType,
        BiomeType biomeType,
        GameObject prefab,
        int radius,
        float density,
        Vector2 position,
        int stableId)
    {
        return new PropData
        {
            _propType = propType,
            _biomeType = biomeType,
            _prefab = prefab,
            _radius = radius,
            _density = density,
            position = position,
            stableId = stableId,
        };
    }
}
