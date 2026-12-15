using UnityEngine;
using UnityEngine.UI;

// A grid of fixed cells whose rows are each centred and as even as they can be (GridLayoutGroup starts every row at
// the same corner, so a short last row sits off to one side): 5 tiles in rows of up to 4 go 3 + 2, 11 go 4 + 4 + 3.
// The Auto-Patrol popup's rewards (2026-12-14). Rows run from the top.
public class CenteredGrid : LayoutGroup
{
    [SerializeField] private Vector2 _cell;
    [SerializeField] private Vector2 _spacing;
    // The most cells in a row.
    [SerializeField] private int _columns;

    private int Rows => rectChildren.Count == 0 ? 0 : (rectChildren.Count + Mathf.Max(1, _columns) - 1) / Mathf.Max(1, _columns);

    // The cells a row holds: the fewest rows, spread evenly over them.
    private int Columns => Rows == 0 ? 0 : (rectChildren.Count + Rows - 1) / Rows;

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
        int cols = Columns;
        float w = padding.horizontal + cols * _cell.x + Mathf.Max(0, cols - 1) * _spacing.x;
        SetLayoutInputForAxis(w, w, -1f, 0);
    }

    public override void CalculateLayoutInputVertical()
    {
        int rows = Rows;
        float h = padding.vertical + rows * _cell.y + Mathf.Max(0, rows - 1) * _spacing.y;
        SetLayoutInputForAxis(h, h, -1f, 1);
    }

    public override void SetLayoutHorizontal() => Place(0);
    public override void SetLayoutVertical() => Place(1);

    private void Place(int axis)
    {
        int n = rectChildren.Count, cols = Columns;
        float inner = rectTransform.rect.width - padding.horizontal;
        for (int i = 0; i < n; i++)
        {
            int row = i / cols, col = i % cols;
            if (axis == 1)
            {
                SetChildAlongAxis(rectChildren[i], 1, padding.top + row * (_cell.y + _spacing.y), _cell.y);
                continue;
            }
            int inRow = Mathf.Min(cols, n - row * cols);
            float rowWidth = inRow * _cell.x + (inRow - 1) * _spacing.x;
            float x = padding.left + (inner - rowWidth) / 2f + col * (_cell.x + _spacing.x);
            SetChildAlongAxis(rectChildren[i], 0, x, _cell.x);
        }
    }
}
