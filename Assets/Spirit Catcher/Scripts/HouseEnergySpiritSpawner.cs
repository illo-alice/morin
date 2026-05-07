using System;
using UnityEngine;

public class HouseEnergySpiritSpawner : MonoBehaviour, IPropDeltaHandler
{
    [SerializeField] private EnergyTube _energyTube;
    [SerializeField] private Building _building;
    [SerializeField] private GameObject _nutcrackerRoot;
    [SerializeField] private GameObject _spiritPrefab;
    [SerializeField] private Transform _spiritSpawnPoint;
    [SerializeField] private PersistentWorldObjectAnchor _spiritAnchor;

    private bool _nutcrackerDisabled;

    private void Awake()
    {
        ResolveReferences();
        ApplyNutcrackerState();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (_energyTube != null)
        {
            _energyTube.OnHouseEnergyCompleted.RemoveListener(OnHouseEnergyCompleted);
            _energyTube.OnHouseEnergyCompleted.AddListener(OnHouseEnergyCompleted);
        }
    }

    private void OnDisable()
    {
        if (_energyTube != null)
            _energyTube.OnHouseEnergyCompleted.RemoveListener(OnHouseEnergyCompleted);
    }

    private void OnHouseEnergyCompleted()
    {
        if (_nutcrackerDisabled)
            return;

        _nutcrackerDisabled = true;
        ApplyNutcrackerState();
        SpawnSpiritIfNeeded();
        ProceduralPropDeltaUtility.SaveFor(gameObject);
    }

    private void SpawnSpiritIfNeeded()
    {
        if (_spiritPrefab == null || _spiritAnchor == null || _spiritAnchor.HasWorldObject)
            return;

        var spawn = _spiritSpawnPoint != null ? _spiritSpawnPoint : transform;
        var instance = Instantiate(_spiritPrefab, spawn.position, spawn.rotation);
        var spirit = instance.GetComponent<SpiritNpc>();

        if (spirit != null)
            spirit.Initialize(_building);

        _spiritAnchor.RegisterSpawned(instance, _spiritPrefab);
        ProceduralPropDeltaUtility.SaveFor(_spiritAnchor.gameObject);
    }

    private void ApplyNutcrackerState()
    {
        if (_nutcrackerRoot != null)
            _nutcrackerRoot.SetActive(!_nutcrackerDisabled);
    }

    private void ResolveReferences()
    {
        if (_energyTube == null)
            _energyTube = GetComponentInChildren<EnergyTube>(true);

        if (_building == null)
            _building = GetComponentInParent<Building>(true);

        if (_spiritAnchor == null)
            _spiritAnchor = GetComponent<PersistentWorldObjectAnchor>();
    }

    public bool TryCaptureDelta(out string deltaJson)
    {
        deltaJson = JsonUtility.ToJson(new Delta
        {
            nutcrackerDisabled = _nutcrackerDisabled
        });
        return true;
    }

    public void ApplyDelta(string deltaJson)
    {
        if (string.IsNullOrEmpty(deltaJson))
            return;

        var delta = JsonUtility.FromJson<Delta>(deltaJson);
        _nutcrackerDisabled = delta.nutcrackerDisabled;
        ApplyNutcrackerState();
    }

    [Serializable]
    private struct Delta
    {
        public bool nutcrackerDisabled;
    }
}
