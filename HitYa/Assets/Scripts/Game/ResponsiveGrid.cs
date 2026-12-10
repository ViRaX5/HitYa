using UnityEngine;
using UnityEngine.UI;

// Automatically sizes a GridLayoutGroup's cells to fit the container width on any screen aspect ratio.
[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup))]
public class ResponsiveGrid : MonoBehaviour
{
    [SerializeField] int columns = 3;
    [SerializeField] float heightToWidthRatio = 1.25f;

    private GridLayoutGroup _grid;
    private RectTransform _rectTransform;

    void OnEnable()
    {
        CacheComponents();
        UpdateCellSize();
    }

    void OnRectTransformDimensionsChange()
    {
        UpdateCellSize();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        CacheComponents();
        UpdateCellSize();
    }
#endif

    private void CacheComponents()
    {
        if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
        if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
    }

    private void UpdateCellSize()
    {
        if (_grid == null || _rectTransform == null || columns <= 0) return;

        float width = _rectTransform.rect.width;
        if (width <= 0f) return;

        float totalHorizontalPadding = _grid.padding.left + _grid.padding.right;
        float totalHorizontalSpacing = _grid.spacing.x * (columns - 1);
        float cellWidth = (width - totalHorizontalPadding - totalHorizontalSpacing) / columns;
        if (cellWidth <= 0f) return;

        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = columns;
        _grid.cellSize = new Vector2(cellWidth, cellWidth * heightToWidthRatio);
    }
}