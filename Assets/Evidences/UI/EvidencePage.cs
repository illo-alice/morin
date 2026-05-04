using System;
using UnityEngine;

public class EvidencePage : MonoBehaviour
{
    [SerializeField] private Transform _cardRoot;
    [SerializeField] private EvidenceCard _evidenceCardPrefab;
    [SerializeField] private SpiritFilter _filter;
    [SerializeField] private BackpackBuilding _backpackBuilding;

    private EvidenceManager _evidenceManager;
    
    private void OnBuildingChange(Building building)
    {
        _evidenceManager = building != null
            ? building.gameObject.GetComponentInChildren<EvidenceManager>(true)
            : null;

        Refresh();
    }
    
    private void Awake()
    {
        _filter.Initialize(SpiritTypeEnum.Values);
        _filter.Bind();
        
        _backpackBuilding.OnBuildingChanged.AddListener(OnBuildingChange);
        _filter.OnChanged.AddListener(OnFilterChanged);

        _evidenceManager = _backpackBuilding.Building != null
            ? _backpackBuilding.Building.gameObject.GetComponentInChildren<EvidenceManager>(true)
            : null;
        
        Refresh();
    }

    private void OnDestroy()
    {
        _backpackBuilding.OnBuildingChanged.RemoveListener(OnBuildingChange);
        _filter.OnChanged.RemoveListener(OnFilterChanged);
        _filter.Unbind();
    }

    private void OnFilterChanged(SpiritType value)
    {
        Refresh();
    }
    
    private void Refresh()
    {
        if (_evidenceManager == null)
            return;
        
        foreach (Transform child in _cardRoot)
        {
            Destroy(child.gameObject);
        }
        
        foreach (var definition in _evidenceManager.EvidencesDefinitionsMap[_filter.Value])
        {
            var card = Instantiate(_evidenceCardPrefab, _cardRoot);
            card.Bind(definition.evidenceName);
        }
    }
}
