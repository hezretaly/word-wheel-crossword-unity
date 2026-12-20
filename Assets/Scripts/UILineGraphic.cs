using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A uGUI element that draws a thick polyline through a list of points.
/// Points are in this RectTransform's local space (relative to its pivot).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UILineGraphic : MaskableGraphic
{
    [SerializeField] private float thickness = 24f;

    private readonly List<Vector2> points = new List<Vector2>();

    public float Thickness
    {
        get => thickness;
        set { thickness = value; SetVerticesDirty(); }
    }

    public void SetPoints(List<Vector2> newPoints)
    {
        points.Clear();
        points.AddRange(newPoints);
        SetVerticesDirty(); // tells uGUI to call OnPopulateMesh again
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[i + 1];
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.01f) continue;

            // Perpendicular to the segment, scaled to half the thickness.
            Vector2 n = new Vector2(-d.y, d.x).normalized * (thickness * 0.5f);

            int v = vh.currentVertCount;
            vh.AddVert(a + n, color, Vector2.zero);
            vh.AddVert(b + n, color, Vector2.zero);
            vh.AddVert(b - n, color, Vector2.zero);
            vh.AddVert(a - n, color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}