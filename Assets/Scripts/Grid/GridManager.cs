using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages grid data, occupancy, and isometric coordinate conversion.
/// Independent of Tilemap and visual logic.
/// </summary>
public class GridManager : MonoBehaviour
{
    private const int k_MinElevation = 0;
    private const int k_MaxElevation = 10;
    [SerializeField] private Grid _unityGrid;
    [SerializeField] private int _mapSizeX = 20;
    [SerializeField] private int _mapSizeY = 20;
    [SerializeField] private TerrainRenderer _terrainRenderer;

    private readonly Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();
    private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>();
    private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>();

    private void Awake() => InitializeGrid();

    /// <summary>Fills the grid with default terrain until biome gen is ready.</summary>
    private void InitializeGrid()
    {
        for (int x = 0; x < _mapSizeX; x++)
            for (int y = 0; y < _mapSizeY; y++)
            {
                var pos = new Vector3Int(x, y, 0);
                _cells[pos] = new GridCell(pos, TerrainType.Loam);
            }
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell) => _cells.TryGetValue(pos, out cell);

    /// <summary>True if every cell in the area exists and is unoccupied.</summary>
    public bool CanPlace(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                if (!_cells.ContainsKey(pos) || _occupiedCells.Contains(pos))
                    return false;
            }
        return true;
    }

    /// <summary>Marks the area as occupied by the placed object.</summary>
    public void Place(Vector2Int origin, Vector2Int size, GameObject placedObject)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                _occupiedCells.Add(pos);
                _placedObjects[pos] = placedObject;
            }
    }

    public void Remove(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                _occupiedCells.Remove(pos);

                if (_placedObjects.TryGetValue(pos, out GameObject obj))
                {
                    if (obj != null) Destroy(obj);
                    _placedObjects.Remove(pos);
                }
            }
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        Vector3Int cell3D = _unityGrid.WorldToCell(worldPosition);
        return new Vector2Int(cell3D.x, cell3D.y);
    }

    public Vector3 CellToWorld(Vector2Int cell)
    {
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, 0);
        return _unityGrid.GetCellCenterWorld(cell3D);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Vector3 corner00 = CellToWorld(new Vector2Int(0, 0));
        Vector3 cornerX0 = CellToWorld(new Vector2Int(_mapSizeX, 0));
        Vector3 corner0Y = CellToWorld(new Vector2Int(0, _mapSizeY));
        Vector3 cornerXY = CellToWorld(new Vector2Int(_mapSizeX, _mapSizeY));

        Gizmos.DrawLine(corner00, cornerX0);
        Gizmos.DrawLine(cornerX0, cornerXY);
        Gizmos.DrawLine(cornerXY, corner0Y);
        Gizmos.DrawLine(corner0Y, corner00);
    }

    public IEnumerable<GridCell> GetAllCells() => _cells.Values;

    public Vector3 CellSize => _unityGrid.cellSize;

    /// <summary>ลบ block บนสุดของ column นี้ออก ลดระดับลง 1.</summary>
    public bool ExcavateColumn(Vector2Int column)
    {
        int height = GetSurfaceHeight(column);
        if (height <= k_MinElevation) return false;

        _cells.Remove(new Vector3Int(column.x, column.y, height));
        _terrainRenderer.RenderAll();
        return true;
    }

    /// <summary>เพิ่ม block ใหม่ทับด้านบน ยกระดับขึ้น 1.</summary>
    public bool ElevateColumn(Vector2Int column, TerrainType terrain)
    {
        int height = GetSurfaceHeight(column);
        if (height >= k_MaxElevation) return false;

        Vector3Int newPos = new Vector3Int(column.x, column.y, height + 1);
        _cells[newPos] = new GridCell(newPos, terrain);
        _terrainRenderer.RenderAll();
        return true;
    }

    /// <summary>Z สูงสุดที่มี block ตันอยู่ใน column นี้ คืน -1 ถ้าไม่มี block เลย.</summary>
    public int GetSurfaceHeight(Vector2Int column)
    {
        int highest = -1;
        for (int z = k_MinElevation; z <= k_MaxElevation; z++)
        {
            if (_cells.ContainsKey(new Vector3Int(column.x, column.y, z)))
                highest = z;
        }
        return highest;
    }
}