using UnityEngine;
using System;

public class SpiritCatcherVisualController : MonoBehaviour
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Transform _anchor;
    
    private GameObject _prefabInstance;
    private CMSContent _activeContent;

    public event Action<bool> ActiveStateChanged;
    public bool IsActive => _prefabInstance != null;
    public Transform Anchor => _anchor;
    public Transform InstanceTransform => _prefabInstance != null ? _prefabInstance.transform : null;
    
    private void ItemChanged(CMSContent item)
    {
        if (item == null || !item.Has<SpiritCatcherFeature>())
        {
            SetActiveCatcher(false);
            return;
        }

        SetActiveCatcher(true, item);
    }
    
    private void OnEnable()
    {
        if (InventoryManager.Instance == null)
            return;

        ItemChanged(InventoryManager.Instance.SelectedItemContent);
        InventoryManager.Instance.SelectedItemChanged += ItemChanged;
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.SelectedItemChanged -= ItemChanged;
    }

    private void SetActiveCatcher(bool active, CMSContent item = null)
    {
        if (active)
        {
            var prefab = GetPrefab(item);

            if (prefab == null || _anchor == null)
                return;

            if (_prefabInstance == null || _activeContent != item)
            {
                ClearInstance();
                _activeContent = item;
                _prefabInstance = Instantiate(prefab, _anchor);
                ActiveStateChanged?.Invoke(_prefabInstance != null);
            }
        }
        else
        {
            ClearInstance();
            ActiveStateChanged?.Invoke(false);
        }
    }

    private GameObject GetPrefab(CMSContent item)
    {
        if (item != null &&
            item.TryGet<IContentPrefabFeature>(out var prefabFeature) &&
            prefabFeature.Prefab != null)
        {
            return prefabFeature.Prefab;
        }

        return _prefab;
    }

    private void ClearInstance()
    {
        if (_prefabInstance == null)
            return;

        Destroy(_prefabInstance);
        _prefabInstance = null;
        _activeContent = null;
    }
}
