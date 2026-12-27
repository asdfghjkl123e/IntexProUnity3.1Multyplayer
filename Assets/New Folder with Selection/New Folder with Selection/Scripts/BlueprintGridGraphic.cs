using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws a lightweight technical grid without creating a texture asset.
/// </summary>
public sealed class BlueprintGridGraphic : MaskableGraphic
{
    private float cellSize = 32f;
    private int majorLineEvery = 5;
    private Color minorLineColor = Color.white;
    private Color majorLineColor = Color.white;
    private float lineThickness = 1f;

    public void Configure(float cellSize, int majorLineEvery, Color minorLineColor, Color majorLineColor, float lineThickness)
    {
        this.cellSize = Mathf.Max(4f, cellSize);
        this.majorLineEvery = Mathf.Max(1, majorLineEvery);
        this.minorLineColor = minorLineColor;
        this.majorLineColor = majorLineColor;
        this.lineThickness = Mathf.Max(0.5f, lineThickness);
        SetVerticesDirty();
    }

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();

        Rect rect = rectTransform.rect;
        int firstColumn = Mathf.FloorToInt(rect.xMin / cellSize) - 1;
        int lastColumn = Mathf.CeilToInt(rect.xMax / cellSize) + 1;
        int firstRow = Mathf.FloorToInt(rect.yMin / cellSize) - 1;
        int lastRow = Mathf.CeilToInt(rect.yMax / cellSize) + 1;

        for (int column = firstColumn; column <= lastColumn; column++)
        {
            float x = column * cellSize;
            bool isMajor = Mathf.Abs(column) % majorLineEvery == 0;
            AddLine(
                vertexHelper,
                new Vector2(x, rect.yMin),
                new Vector2(x, rect.yMax),
                isMajor ? majorLineColor : minorLineColor);
        }

        for (int row = firstRow; row <= lastRow; row++)
        {
            float y = row * cellSize;
            bool isMajor = Mathf.Abs(row) % majorLineEvery == 0;
            AddLine(
                vertexHelper,
                new Vector2(rect.xMin, y),
                new Vector2(rect.xMax, y),
                isMajor ? majorLineColor : minorLineColor);
        }
    }

    private void AddLine(VertexHelper vertexHelper, Vector2 start, Vector2 end, Color lineColor)
    {
        Vector2 direction = (end - start).normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x) * (lineThickness * 0.5f);

        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = lineColor;

        vertex.position = start - perpendicular;
        vertexHelper.AddVert(vertex);
        vertex.position = start + perpendicular;
        vertexHelper.AddVert(vertex);
        vertex.position = end + perpendicular;
        vertexHelper.AddVert(vertex);
        vertex.position = end - perpendicular;
        vertexHelper.AddVert(vertex);

        int index = vertexHelper.currentVertCount - 4;
        vertexHelper.AddTriangle(index, index + 1, index + 2);
        vertexHelper.AddTriangle(index + 2, index + 3, index);
    }
}
