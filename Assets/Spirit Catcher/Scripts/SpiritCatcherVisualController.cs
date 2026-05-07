using UnityEngine;
using System;

public class SpiritCatcherVisualController : MonoBehaviour
{
    [SerializeField] private SpiritCatcherDefinition _spiritCatcherDefinition;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Transform _anchor;
    
    private GameObject _prefabInstance;

    public event Action<bool> ActiveStateChanged;
    public bool IsActive => _prefabInstance != null;
    public Transform Anchor => _anchor;
    public Transform InstanceTransform => _prefabInstance != null ? _prefabInstance.transform : null;
    
    private void ItemChanged(IItemData item)
    {
        if (item == null)
        {
            SetActiveCatcher(false);
        }
        else if (item.Id == _spiritCatcherDefinition.Id)
        {
            SetActiveCatcher(true);
        }
        else
        {
            SetActiveCatcher(false);
        }
    }
    
    private void OnEnable()
    {
        ItemChanged(InventoryManager.Instance.SelectedItemData);
        InventoryManager.Instance.SelectedItemChanged += ItemChanged;
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.SelectedItemChanged -= ItemChanged;
    }

    private void SetActiveCatcher(bool active)
    {
        if (active)
        {
            if (_prefabInstance == null)
            {
                _prefabInstance = Instantiate(_prefab, _anchor);
                ActiveStateChanged?.Invoke(true);
            }
        }
        else
        {
            if (_prefabInstance != null)
            {
                Destroy(_prefabInstance);
                _prefabInstance = null;
                ActiveStateChanged?.Invoke(false);
            }
        }
    }
}
