using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Hydrosphere.Tilemaps;

public class GridManager : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("unityGrid")] private Grid _unityGrid;
    [SerializeField, FormerlySerializedAs("mapSizeX")] private int _mapSizeX = 20;
    [SerializeField, FormerlySerializedAs("mapSizeY")] private int _mapSizeY = 20;

    private Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
    private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
    private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.
    private GridCoordinateConverter _coordinates;

    public TileManager TileManager;
    public static GridManager Instance { get; private set; }

    // Loads every existing tile once; ColumnChanged keeps it current afterwards.
    private void InitializeGrid()
    {
        _cells = TileManager.GetAllGridCells();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        InitializeGrid();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (TileManager != null)
            TileManager.ColumnChanged += RefreshColumn;
    }

    private void OnDisable()
    {
        if (TileManager != null)
            TileManager.ColumnChanged -= RefreshColumn;
    }

    // Rebuilds the cached cells of one column from the tilemap (the source of truth).
    private void RefreshColumn(Vector2Int column)
    {
        for (int z = TileManager.MinElevation; z <= TileManager.MaxElevation; z++)
        {
            var pos = new Vector3Int(column.x, column.y, z);
            TerrainType? terrain = TileManager.GetTerrainAt(pos);

            if (terrain.HasValue)
                _cells[pos] = new GridCell(pos, terrain.Value);
            else
                _cells.Remove(pos);
        }
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell)
        => _cells.TryGetValue(pos, out cell);

    public IEnumerable<GridCell> GetAllCells() => _cells.Values;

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

    public bool IsCellOccupied(Vector3Int position) => _occupiedCells.Contains(position);

    // Terrain edits go through these so a structure is never buried or left floating.
    // _cells is updated by RefreshColumn when TileManager raises ColumnChanged.
    public bool CanElevateColumn(Vector2Int column)
        => !IsSurfaceOccupied(column) && TileManager.CanElevateColumn(column);

    public bool CanExcavateColumn(Vector2Int column)
        => !IsSurfaceOccupied(column) && TileManager.CanExcavateColumn(column);

    // Adds a block on top of the column; an empty column gets its z=0 floor block.
    public bool ElevateColumn(Vector2Int column, TerrainType terrain)
        => CanElevateColumn(column) && TileManager.ElevateColumn(column, terrain);

    // Removes the top block of the column; the z=0 floor is never removed.
    public bool ExcavateColumn(Vector2Int column)
        => CanExcavateColumn(column) && TileManager.ExcavateColumn(column);

    private bool IsSurfaceOccupied(Vector2Int column)
        => _occupiedCells.Contains(new Vector3Int(column.x, column.y, TileManager.GetSurfaceHeight(column)));

    // Checks whether all cells in the specified area are available for placement.
    // allowWater lets a cell with an existing water tile count as valid ground too,
    // for structures (like WaterGate) meant to span a water channel.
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

    // Created on first use so edit-mode callers (gizmos) work without Awake. Null until TileManager is assigned.
    private GridCoordinateConverter Coordinates
    {
        get
        {
            if (_coordinates == null && TileManager != null)
                _coordinates = new GridCoordinateConverter(
                    _unityGrid, TileManager.GetSurfaceHeight, TileManager.MinElevation, TileManager.MaxElevation);
            return _coordinates;
        }
    }

    // Screen/world position to the column whose top face is visible there.
    public Vector2Int WorldToCell(Vector3 worldPosition) => Coordinates.WorldToColumn(worldPosition);

    // Center of the column's top face.
    public Vector3 CellToWorld(Vector2Int cell) => Coordinates.ColumnTopToWorld(cell);

    // Center of one block.
    public Vector3 CellToWorld(Vector3Int cell3D) => Coordinates.CellCenterToWorld(cell3D);

    private void OnDrawGizmos()
    {
        if (Coordinates == null) return;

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

    // Structure anchor on top of the column's surface (CanPlace guarantees a flat footprint).
    public Vector3 GetStructurePlacementPosition(Vector2Int origin)
    {
        int surfaceHeight = Mathf.Max(0, TileManager.GetSurfaceHeight(origin));
        return _unityGrid.CellToWorld(new Vector3Int(origin.x, origin.y, surfaceHeight));
    }
}