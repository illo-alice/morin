using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProceduralSpawn", menuName = "Game Content/Features/Structures/Procedural Spawn")]
public class ProceduralSpawnFeature : CMSFeature
{
    [SerializeField, HideInInspector] private BiomeType _biomeType;
    [SerializeField] private List<BiomeType> _biomes = new();
    [SerializeField] private GameObject _prefab;
    [SerializeField, Min(0)] private int _radius = 2;
    [SerializeField, Min(0f)] private float _density = 0.001f;
    [SerializeField, Min(0)] private int _spawnPriority;
    [SerializeField] private bool _spawnInProceduralWorld = true;

    [Header("Region Placement")]
    [SerializeField] private bool _spawnPerBiomeRegion;
    [SerializeField, Min(0)] private int _minPerRegion = 1;
    [SerializeField, Min(0)] private int _maxPerRegion = 1;

    public IReadOnlyList<BiomeType> Biomes => _biomes;
    public BiomeType PrimaryBiome => _biomes != null && _biomes.Count > 0 ? _biomes[0] : _biomeType;
    public GameObject Prefab => _prefab;
    public int Radius => Mathf.Max(0, _radius);
    public float Density => Mathf.Max(0f, _density);
    public int SpawnPriority => _spawnPriority;
    public bool SpawnInProceduralWorld => _spawnInProceduralWorld && _prefab != null;
    public bool SpawnPerBiomeRegion => _spawnPerBiomeRegion;
    public int MinPerRegion => Mathf.Max(0, _minPerRegion);
    public int MaxPerRegion => Mathf.Max(MinPerRegion, _maxPerRegion);

    public bool AllowsBiome(BiomeType biomeType)
    {
        if (_biomes == null || _biomes.Count == 0)
            return biomeType == _biomeType;

        for (var i = 0; i < _biomes.Count; i++)
        {
            if (_biomes[i] == biomeType)
                return true;
        }

        return false;
    }
}
