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

    private Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
    private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
    private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.

    public TileManager TileManager;

    /// <summary>
    /// Initializes all cells with a temporary default terrain.
    /// Biome generation will overwrite terrain data later.
    /// </summary>
    private void InitializeGrid(){
        _cells = TileManager.GetAllGridCells();
    }

    private void Awake()
    {
        InitializeGrid();
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell)
        => _cells.TryGetValue(pos, out cell);

    public bool TryGetPlacedObject(Vector3Int pos, out GameObject placedObject)
        => _placedObjects.TryGetValue(pos, out placedObject);

    public bool IsExistCell(Vector3Int position)
    {
        return _cells.ContainsKey(position);
    }

    public bool IsCellBlocked(Vector3Int position)
    {
    return _cells.ContainsKey(position) || _occupiedCells.Contains(position);
    }

    public void PlaceGrid(Vector3Int position, TerrainType gridType)
    {
        _cells[position] = new GridCell(position, gridType);
        TileManager.AddGridTile(position, gridType);
    }

    // simplified it by return if the grid is occupied, since the Structure has a refund when being destroyed.
    public bool RemoveGrid(Vector3Int position){
        if (_occupiedCells.Contains(position)) return false;

        _cells.Remove(position);
        TileManager.RemoveGridTile(position);
        return true;
    }

    /// <summary>
    /// Checks whether all cells in the specified area are available for placement.
    /// allowWater lets a cell with an existing water tile count as valid ground too,
    /// for structures (like WaterGate) meant to span a water channel.
    /// </summary>
    public bool CanPlace(Vector2Int origin, Vector2Int size, bool allowWater = false)
    {
        int? requiredHeight = null;

        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var column = new Vector2Int(origin.x + x, origin.y + y);
                int surfaceHeight = TileManager.GetSurfaceHeight(column);
                var pos = new Vector3Int(column.x, column.y, surfaceHeight);

                bool hasGround = surfaceHeight >= 0;
                bool hasWater = allowWater && TileManager != null && TileManager.HasWaterTile(pos);

                if ((!hasGround && !hasWater) || _occupiedCells.Contains(pos))
                    return false;

                if (!hasGround) continue;

                if (requiredHeight == null)
                    requiredHeight = surfaceHeight;
                else if (surfaceHeight != requiredHeight)
                    return false;
            }
        return true;
    }

    public void Place(Vector2Int origin, Vector2Int size, GameObject placedObject)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var column = new Vector2Int(origin.x + x, origin.y + y);
                int surfaceHeight = TileManager.GetSurfaceHeight(column);
                var pos = new Vector3Int(column.x, column.y, surfaceHeight);
                _occupiedCells.Add(pos);
                _placedObjects[pos] = placedObject;
            }
    }

    public void Remove(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var column = new Vector2Int(origin.x + x, origin.y + y);
                int surfaceHeight = TileManager.GetSurfaceHeight(column);
                var pos = new Vector3Int(column.x, column.y, surfaceHeight);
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