using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Props", menuName = "Procedural /Props")]
public class Props : ScriptableObject
{
    public List<PropData> values;
    [SerializeField] private EnergyManipulatorPropConfig _energyManipulator = new();

    public EnergyManipulatorPropConfig EnergyManipulator => _energyManipulator;
}

[System.Serializable]
public class EnergyManipulatorPropConfig
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private int _radius = 8;
    [SerializeField] private float _density = 0.00006f;
    [SerializeField, Min(0)] private int _minPerRegion = 1;
    [SerializeField, Min(0)] private int _maxPerRegion = 1;

    public GameObject Prefab => _prefab;
    public int Radius => Mathf.Max(0, _radius);
    public float Density => Mathf.Max(0f, _density);
    public int MinPerRegion => Mathf.Max(0, _minPerRegion);
    public int MaxPerRegion => Mathf.Max(MinPerRegion, _maxPerRegion);
    public bool Enabled => _prefab != null && MaxPerRegion > 0;
}
