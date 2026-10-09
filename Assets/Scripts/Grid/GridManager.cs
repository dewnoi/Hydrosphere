using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Hydrosphere.Tilemaps;

public class GridManager : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("unityGrid")] private Grid _unityGrid;
    [SerializeField, FormerlySerializedAs("mapSizeX")] private int _mapSizeX = 20;
    [SerializeField, FormerlySerializedAs("mapSizeY")] private int _mapSizeY = 20;
    [SerializeField] private TerrainRenderer _terrainRenderer;

    private Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
    private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
    private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.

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

    // _cells is updated by RefreshColumn when TileManager raises ColumnChanged
    public void PlaceGrid(Vector3Int position, TerrainType gridType)
    {
        TileManager.AddGridTile(position, gridType);
    }

    // Removes the top block of the column at position, using the same rule as excavation:
    // z=0 is the floor and is never removed. Fails if a structure sits on the cell.
    public bool RemoveGrid(Vector3Int position)
    {
        if (_occupiedCells.Contains(position)) return false;

        var column = new Vector2Int(position.x, position.y);
        return TileManager.ExcavateColumn(column);
    }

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

    // Screen/world position to column, accounting for elevation.
    // Taller blocks are drawn higher on screen and in front, so check from the top down
    // and return the first column whose surface is exactly at the tested height.
    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        for (int h = TileManager.MaxElevation; h >= TileManager.MinElevation; h--)
        {
            Vector3Int candidate = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(h));
            var column = new Vector2Int(candidate.x, candidate.y);

            if (TileManager.GetSurfaceHeight(column) == h)
                return column;
        }

        // Nothing hit: fall back to the z=0 plane
        Vector3Int flat = _unityGrid.WorldToCell(worldPosition);
        return new Vector2Int(flat.x, flat.y);
    }

    // World-space shift the Grid applies to a block stacked at the given height, relative to z=0.
    // Shared by WorldToCell and CellToWorld(Vector2Int), so the picked cell always matches the cursor drawn on it.
    // Uses the integer CellToWorld: CellToLocalInterpolated does not apply the z offset for this layout.
    private Vector3 GetTopFaceShift(int height)
        => _unityGrid.CellToWorld(new Vector3Int(0, 0, height)) - _unityGrid.CellToWorld(Vector3Int.zero);

    private const float k_CellCenterOffset = 0.5f;
    private const float k_TopFaceZOffset = 0.5f;

    // Grid to Screen (isometric) — 2D overload, returns the center of the column's top face
    public Vector3 CellToWorld(Vector2Int cell)
    {
        int surfaceHeight = TileManager != null ? Mathf.Max(0, TileManager.GetSurfaceHeight(cell)) : 0;

        // Center of the cell on the z=0 plane, then lifted by the column's height
        Vector3 localCenter = _unityGrid.CellToLocalInterpolated(
            new Vector3(cell.x + k_CellCenterOffset, cell.y + k_CellCenterOffset, -k_TopFaceZOffset));
        return _unityGrid.LocalToWorld(localCenter) + GetTopFaceShift(surfaceHeight);
    }

    // Grid to Screen (isometric) — 3D overload, respects actual column height for correct Y offset
    public Vector3 CellToWorld(Vector3Int cell3D)
    {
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

    // Structure anchor on top of the column's surface (CanPlace guarantees a flat footprint).
    public Vector3 GetStructurePlacementPosition(Vector2Int origin)
    {
        int surfaceHeight = Mathf.Max(0, TileManager.GetSurfaceHeight(origin));
        return _unityGrid.CellToWorld(new Vector3Int(origin.x, origin.y, surfaceHeight));
    }
}