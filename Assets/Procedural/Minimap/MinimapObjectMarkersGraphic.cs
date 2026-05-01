using UnityEngine;
using UnityEngine.UI;

public class MinimapObjectMarkersGraphic : MaskableGraphic
{
    [SerializeField, Min(1f)] private float _objectMarkerSize = 7f;
    [SerializeField, Min(1f)] private float _selectedMarkerSize = 15f;
    [SerializeField, Min(1f)] private float _playerMarkerSize = 12f;
    [SerializeField] private bool _drawObjectMarkers;
    [SerializeField] private Color _buildingMarkerColor = new(0.95f, 0.16f, 0.12f, 1f);
    [SerializeField] private Color _furnaceMarkerColor = new(1f, 0.55f, 0.08f, 1f);
    [SerializeField] private Color _cageMarkerColor = new(0.08f, 0.75f, 1f, 1f);
    [SerializeField] private Color _funnelMarkerColor = new(0.18f, 1f, 0.42f, 1f);
    [SerializeField] private Color _energyManipulatorMarkerColor = new(0.74f, 0.33f, 1f, 1f);
    [SerializeField] private Color _selectedMarkerColor = new(1f, 0.92f, 0.18f, 1f);
    [SerializeField] private Color _playerMarkerColor = new(0.15f, 0.35f, 1f, 1f);

    private MinimapManager _manager;
    private Rect _uvRect = new(0f, 0f, 1f, 1f);
    private Vector2 _playerPoint;
    private float _playerYawDegrees;
    private int? _selectedObjectId;
    private bool _hasPlayer;

    public void Bind(MinimapManager manager)
    {
        _manager = manager;
        SetVerticesDirty();
    }

    public void SetView(Rect uvRect, int? selectedObjectId, bool hasPlayer, Vector2 playerPoint)
    {
        SetView(uvRect, selectedObjectId, hasPlayer, playerPoint, 0f);
    }

    public void SetView(Rect uvRect, int? selectedObjectId, bool hasPlayer, Vector2 playerPoint, float playerYawDegrees)
    {
        _uvRect = uvRect;
        _selectedObjectId = selectedObjectId;
        _hasPlayer = hasPlayer;
        _playerPoint = playerPoint;
        _playerYawDegrees = playerYawDegrees;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (_manager == null || _uvRect.width <= 0f || _uvRect.height <= 0f)
            return;

        if (_drawObjectMarkers)
        {
            var objects = _manager.Objects;

            if (objects != null)
            {
                for (var i = 0; i < objects.Count; i++)
                {
                    var info = objects[i];
                    var mapPoint = _manager.WorldToNormalizedMapPoint(info.Position);

                    if (!TryMapToLocalPoint(mapPoint, out var localPoint))
                        continue;

                    var selected = _selectedObjectId.HasValue && info.StableId == _selectedObjectId.Value;
                    AddQuad(
                        vh,
                        localPoint,
                        selected ? _selectedMarkerSize : _objectMarkerSize,
                        selected ? _selectedMarkerColor : GetMarkerColor(info)
                    );
                }
            }
        }

        if (_hasPlayer && TryMapToLocalPoint(_playerPoint, out var playerLocalPoint))
            AddArrow(vh, playerLocalPoint, _playerMarkerSize, _playerYawDegrees, _playerMarkerColor);
    }

    private bool TryMapToLocalPoint(Vector2 mapPoint, out Vector2 localPoint)
    {
        localPoint = default;

        if (mapPoint.x < _uvRect.xMin || mapPoint.x > _uvRect.xMax ||
            mapPoint.y < _uvRect.yMin || mapPoint.y > _uvRect.yMax)
            return false;

        var rect = rectTransform.rect;
        var localX = Mathf.InverseLerp(_uvRect.xMin, _uvRect.xMax, mapPoint.x);
        var localY = Mathf.InverseLerp(_uvRect.yMin, _uvRect.yMax, mapPoint.y);
        localPoint = new Vector2(
            Mathf.Lerp(rect.xMin, rect.xMax, localX),
            Mathf.Lerp(rect.yMin, rect.yMax, localY)
        );
        return true;
    }

    private void AddQuad(VertexHelper vh, Vector2 center, float size, Color markerColor)
    {
        var halfSize = size * 0.5f;
        var startIndex = vh.currentVertCount;
        var vertex = UIVertex.simpleVert;
        vertex.color = markerColor;

        vertex.position = new Vector2(center.x - halfSize, center.y - halfSize);
        vh.AddVert(vertex);
        vertex.position = new Vector2(center.x - halfSize, center.y + halfSize);
        vh.AddVert(vertex);
        vertex.position = new Vector2(center.x + halfSize, center.y + halfSize);
        vh.AddVert(vertex);
        vertex.position = new Vector2(center.x + halfSize, center.y - halfSize);
        vh.AddVert(vertex);

        vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
        vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
    }

    private void AddArrow(VertexHelper vh, Vector2 center, float size, float yawDegrees, Color markerColor)
    {
        var forward = new Vector2(Mathf.Sin(yawDegrees * Mathf.Deg2Rad), Mathf.Cos(yawDegrees * Mathf.Deg2Rad));
        var right = new Vector2(forward.y, -forward.x);
        var startIndex = vh.currentVertCount;
        var vertex = UIVertex.simpleVert;
        vertex.color = markerColor;

        vertex.position = center + forward * size;
        vh.AddVert(vertex);
        vertex.position = center - forward * (size * 0.55f) - right * (size * 0.55f);
        vh.AddVert(vertex);
        vertex.position = center - forward * (size * 0.25f);
        vh.AddVert(vertex);
        vertex.position = center - forward * (size * 0.55f) + right * (size * 0.55f);
        vh.AddVert(vertex);

        vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
        vh.AddTriangle(startIndex, startIndex + 2, startIndex + 3);
    }

    private Color GetMarkerColor(MinimapObjectInfo info)
    {
        if (info.Kind == MinimapObjectKind.Building)
            return _buildingMarkerColor;

        switch (info.PropType)
        {
            case PropType.Furnace:
                return _furnaceMarkerColor;
            case PropType.Cage:
                return _cageMarkerColor;
            case PropType.Funnel:
                return _funnelMarkerColor;
            case PropType.EnergyManipulator:
                return _energyManipulatorMarkerColor;
            default:
                return _selectedMarkerColor;
        }
    }
}
