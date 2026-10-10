using System;
using UnityEngine;

/// <summary>
/// Converts between world positions and grid columns on the isometric (Z as Y) grid, accounting for column height.
/// Holds no tile data: column heights come from the delegate passed in.
/// </summary>
public class GridCoordinateConverter
{
    private const float k_CellCenterOffset = 0.5f;
    private const float k_HalfBlock = 0.5f; // A tile's pivot is the block's center, so its top face is half a block higher

    private readonly Grid _unityGrid;
    private readonly Func<Vector2Int, int> _getSurfaceHeight;
    private readonly int _minHeight;
    private readonly int _maxHeight;

    public GridCoordinateConverter(Grid unityGrid, Func<Vector2Int, int> getSurfaceHeight, int minHeight, int maxHeight)
    {
        _unityGrid = unityGrid;
        _getSurfaceHeight = getSurfaceHeight;
        _minHeight = minHeight;
        _maxHeight = maxHeight;
    }

    // World position to the column whose top face is drawn there.
    // Taller columns are drawn higher and in front, so test from the top down
    // and return the first column whose surface is exactly at the tested height.
    public Vector2Int WorldToColumn(Vector3 worldPosition)
    {
        for (int h = _maxHeight; h >= _minHeight; h--)
        {
            Vector3Int candidate = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(h));
            var column = new Vector2Int(candidate.x, candidate.y);

            if (_getSurfaceHeight(column) == h)
                return column;
        }

        // Nothing hit: fall back to the floor's top face
        Vector3Int floor = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(_minHeight));
        return new Vector2Int(floor.x, floor.y);
    }

    // Center of the column's top face. An empty column uses the floor height.
    public Vector3 ColumnTopToWorld(Vector2Int column)
    {
        int surfaceHeight = Mathf.Max(_minHeight, _getSurfaceHeight(column));

        Vector3 localCenter = _unityGrid.CellToLocalInterpolated(
            new Vector3(column.x + k_CellCenterOffset, column.y + k_CellCenterOffset, 0f));
        return _unityGrid.LocalToWorld(localCenter) + GetTopFaceShift(surfaceHeight);
    }

    // Center of one block (where its tile pivot sits).
    public Vector3 CellCenterToWorld(Vector3Int cell) => _unityGrid.GetCellCenterWorld(cell);

    // World-space shift from the z=0 cell center to the top face of a block stacked at the given height.
    // Shared by WorldToColumn and ColumnTopToWorld, so the picked column always matches the cursor drawn on it.
    // Uses the integer CellToWorld: CellToLocalInterpolated does not apply the z offset for this layout.
    private Vector3 GetTopFaceShift(int height)
    {
        Vector3 origin = _unityGrid.CellToWorld(Vector3Int.zero);
        Vector3 blockShift = _unityGrid.CellToWorld(new Vector3Int(0, 0, height)) - origin;
        Vector3 oneBlock = _unityGrid.CellToWorld(new Vector3Int(0, 0, 1)) - origin;
        return blockShift + oneBlock * k_HalfBlock;
    }
}
