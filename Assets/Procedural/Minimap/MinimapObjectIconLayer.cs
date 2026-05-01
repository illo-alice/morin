using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapObjectIconLayer : MonoBehaviour
{
    [SerializeField] private RectTransform _markerRoot;
    [SerializeField, Min(0.01f)] private float _iconSize = 32f;
    [SerializeField, Min(0.01f)] private float _selectedIconSize = 40f;
    [SerializeField] private Color _iconColor = Color.white;
    [SerializeField] private Color _selectedIconColor = new(1f, 0.92f, 0.18f, 1f);
    [SerializeField] private Sprite _buildingIcon;
    [SerializeField] private Sprite _furnaceIcon;
    [SerializeField] private Sprite _cageIcon;
    [SerializeField] private Sprite _funnelIcon;
    [SerializeField] private Sprite _energyManipulatorIcon;
    [SerializeField] private Sprite _defaultStructureIcon;

    private readonly List<Entry> _entries = new();
    private MinimapManager _manager;
    private Rect _uvRect = new(0f, 0f, 1f, 1f);
    private int? _selectedObjectId;
    private Action<MinimapObjectInfo> _clicked;

    private RectTransform MarkerRoot => _markerRoot != null ? _markerRoot : (RectTransform)transform;

    public void Bind(MinimapManager manager, Action<MinimapObjectInfo> clicked)
    {
        _manager = manager;
        _clicked = clicked;
        Refresh();
    }

    public void SetView(Rect uvRect, int? selectedObjectId)
    {
        _uvRect = uvRect;
        _selectedObjectId = selectedObjectId;
        Refresh();
    }

    private void OnDisable()
    {
        for (var i = 0; i < _entries.Count; i++)
            _entries[i].Root.SetActive(false);
    }

    private void Refresh()
    {
        if (_manager == null)
        {
            HideFrom(0);
            return;
        }

        var objects = _manager.Objects;
        var visibleIndex = 0;

        for (var i = 0; i < objects.Count; i++)
        {
            var info = objects[i];
            var mapPoint = _manager.WorldToNormalizedMapPoint(info.Position);

            if (!TryMapToAnchoredPoint(mapPoint, out var anchoredPoint))
                continue;

            var icon = GetIcon(info);

            if (icon == null)
                continue;

            var entry = GetOrCreateEntry(visibleIndex);
            var selected = _selectedObjectId.HasValue && info.StableId == _selectedObjectId.Value;
            entry.Root.SetActive(true);
            entry.Rect.anchoredPosition = anchoredPoint;
            entry.Rect.sizeDelta = Vector2.one * (selected ? _selectedIconSize : _iconSize);
            entry.Image.sprite = icon;
            entry.Image.color = selected ? _selectedIconColor : _iconColor;
            entry.Image.raycastTarget = true;
            entry.Info = info;
            visibleIndex++;
        }

        HideFrom(visibleIndex);
    }

    private bool TryMapToAnchoredPoint(Vector2 mapPoint, out Vector2 anchoredPoint)
    {
        anchoredPoint = default;

        if (mapPoint.x < _uvRect.xMin || mapPoint.x > _uvRect.xMax ||
            mapPoint.y < _uvRect.yMin || mapPoint.y > _uvRect.yMax)
            return false;

        var root = MarkerRoot;
        var rect = root.rect;
        var localX = Mathf.InverseLerp(_uvRect.xMin, _uvRect.xMax, mapPoint.x);
        var localY = Mathf.InverseLerp(_uvRect.yMin, _uvRect.yMax, mapPoint.y);
        anchoredPoint = new Vector2(
            Mathf.Lerp(rect.xMin, rect.xMax, localX),
            Mathf.Lerp(rect.yMin, rect.yMax, localY)
        );
        return true;
    }

    private Entry GetOrCreateEntry(int index)
    {
        while (_entries.Count <= index)
            _entries.Add(CreateEntry());

        return _entries[index];
    }

    private Entry CreateEntry()
    {
        var root = new GameObject("Minimap Object Icon", typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(MarkerRoot, false);

        var rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        var image = root.GetComponent<Image>();
        image.preserveAspect = true;

        var button = root.GetComponent<Button>();
        var entry = new Entry(root, rect, image, button);
        button.onClick.AddListener(() =>
        {
            if (entry.Info != null)
                _clicked?.Invoke(entry.Info);
        });

        return entry;
    }

    private void HideFrom(int startIndex)
    {
        for (var i = startIndex; i < _entries.Count; i++)
            _entries[i].Root.SetActive(false);
    }

    private Sprite GetIcon(MinimapObjectInfo info)
    {
        if (info.Kind == MinimapObjectKind.Building && _buildingIcon != null)
            return _buildingIcon;

        switch (info.PropType)
        {
            case PropType.Furnace when _furnaceIcon != null:
                return _furnaceIcon;
            case PropType.Cage when _cageIcon != null:
                return _cageIcon;
            case PropType.Funnel when _funnelIcon != null:
                return _funnelIcon;
            case PropType.EnergyManipulator when _energyManipulatorIcon != null:
                return _energyManipulatorIcon;
            default:
                return _defaultStructureIcon;
        }
    }

    private sealed class Entry
    {
        public GameObject Root { get; }
        public RectTransform Rect { get; }
        public Image Image { get; }
        public MinimapObjectInfo Info { get; set; }

        public Entry(GameObject root, RectTransform rect, Image image, Button button)
        {
            Root = root;
            Rect = rect;
            Image = image;
        }
    }
}
