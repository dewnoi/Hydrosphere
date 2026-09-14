using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;

/// <summary>
/// Manages grid data, occupancy, and isometric coordinate conversion.
/// Independent of Tilemap and visual logic.
/// </summary>
public class GridManager : MonoBehaviour
{
    [SerializeField] private Grid _unityGrid;
    [SerializeField] private int _mapSizeX = 20;
    [SerializeField] private int _mapSizeY = 20;
    [SerializeField] private TerrainRenderer _terrainRenderer;

    private Dictionary<Vector3Int, GridCell> cells = new Dictionary<Vector3Int, GridCell>();
    private readonly HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>();
    private readonly Dictionary<Vector3Int, GameObject> placedObjects = new Dictionary<Vector3Int, GameObject>();

    public TileManager TileManager;

    private void InitializeGrid()
    {
        cells = TileManager.GetAllGridCells();
    }

    private void Awake()
    {
        InitializeGrid();
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell)
        => cells.TryGetValue(pos, out cell);

    public bool TryGetPlacedObject(Vector3Int pos, out GameObject placedObject)
        => placedObjects.TryGetValue(pos, out placedObject);

    public bool IsExistCell(Vector3Int position)
    {
        return cells.ContainsKey(position);
    }

    public bool IsAvailableCell(Vector3Int position)
    {
        return cells.ContainsKey(position) || occupiedCells.Contains(position);
    }

    public void PlaceGrid(Vector3Int position, TerrainType gridType)
    {
        cells[position] = new GridCell(position, gridType);
        TileManager.AddGridTile(position, gridType);
    }

    public void RemoveGrid(Vector3Int position)
    {
        cells.Remove(position);
        TileManager.RemoveGridTile(position);
    }

    /// <summary>
    /// Checks whether all cells in the specified area are available for placement.
    /// allowWater lets a cell with an existing water tile count as valid ground too,
    /// for structures (like WaterGate) meant to span a water channel.
    /// </summary>
    public bool CanPlace(Vector2Int origin, Vector2Int size, bool allowWater = false)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);

                bool hasGround = cells.ContainsKey(pos);
                bool hasWater = allowWater && TileManager != null && TileManager.HasWaterTile(pos);

                if ((!hasGround && !hasWater) || occupiedCells.Contains(pos))
                    return false;
            }
        return true;
    }

    public void Place(Vector2Int origin, Vector2Int size, GameObject placedObject)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                occupiedCells.Add(pos);
                placedObjects[pos] = placedObject;
            }
    }

    public void Remove(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                occupiedCells.Remove(pos);

                if (placedObjects.TryGetValue(pos, out GameObject obj))
                {
                    if (obj != null) Destroy(obj);
                    placedObjects.Remove(pos);
                }
            }
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        Vector3Int cell3D = _unityGrid.WorldToCell(worldPosition);
        return new Vector2Int(cell3D.x, cell3D.y);
    }

    // Grid to Screen (isometric)
    public Vector3 CellToWorld(Vector2Int cell)
    {
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, 1);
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

    public int MapSizeX => _mapSizeX;
    public int MapSizeY => _mapSizeY;
    public Grid UnityGrid => _unityGrid;

    public Vector3 CellSize => _unityGrid.cellSize;

    public Vector3 GetStructurePlacementPosition(Vector2Int origin)
    {
        return _unityGrid.CellToWorld(new Vector3Int(origin.x, origin.y, 0));
    }
}