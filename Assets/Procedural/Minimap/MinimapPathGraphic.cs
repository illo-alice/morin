using UnityEngine;
using UnityEngine.UI;

public class MinimapPathGraphic : MaskableGraphic
{
    [SerializeField, Min(1f)] private float _thickness = 4f;

    private Rect _uvRect = new(0f, 0f, 1f, 1f);
    private Vector2 _start;
    private Vector2 _end;
    private bool _hasPath;

    public void SetPath(Vector2 start, Vector2 end, Rect uvRect)
    {
        _start = start;
        _end = end;
        _uvRect = uvRect;
        _hasPath = true;
        SetVerticesDirty();
    }

    public void ClearPath()
    {
        _hasPath = false;
        SetVerticesDirty();
    }

    public void SetUvRect(Rect uvRect)
    {
        _uvRect = uvRect;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (!_hasPath || _uvRect.width <= 0f || _uvRect.height <= 0f)
            return;

        if (!TryMapToLocalPoint(_start, out var startLocal) || !TryMapToLocalPoint(_end, out var endLocal))
            return;

        var direction = endLocal - startLocal;

        if (direction.sqrMagnitude <= 0.01f)
            return;

        var normal = new Vector2(-direction.y, direction.x).normalized * (_thickness * 0.5f);
        var vertex = UIVertex.simpleVert;
        vertex.color = color;

        vertex.position = startLocal + normal;
        vh.AddVert(vertex);
        vertex.position = startLocal - normal;
        vh.AddVert(vertex);
        vertex.position = endLocal - normal;
        vh.AddVert(vertex);
        vertex.position = endLocal + normal;
        vh.AddVert(vertex);

        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

    private bool TryMapToLocalPoint(Vector2 mapPoint, out Vector2 localPoint)
    {
        localPoint = default;

        var rect = rectTransform.rect;
        var localX = Mathf.Clamp01(Mathf.InverseLerp(_uvRect.xMin, _uvRect.xMax, mapPoint.x));
        var localY = Mathf.Clamp01(Mathf.InverseLerp(_uvRect.yMin, _uvRect.yMax, mapPoint.y));
        localPoint = new Vector2(
            Mathf.Lerp(rect.xMin, rect.xMax, localX),
            Mathf.Lerp(rect.yMin, rect.yMax, localY)
        );
        return true;
    }
}
