using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;

/// <summary>
/// Manages grid data, occupancy, and isometric coordinate conversion.
/// Independent of Tilemap and visual logic.
/// </summary>
public class GridManager : MonoBehaviour
{
    [SerializeField] private Grid unityGrid;
    [SerializeField] private int mapSizeX = 20;
    [SerializeField] private int mapSizeY = 20;

    private Dictionary<Vector3Int, GridCell> cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
    private readonly HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
    private readonly Dictionary<Vector3Int, GameObject> placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.
    // Placeholder for elevation, just store that highest surface of each x, y
    private readonly Dictionary<Vector2Int, int> surfaceLevels = new Dictionary<Vector2Int, int>();

    public TileManager TileManager;
    public static GridManager Instance { get; private set; }

    /// <summary>
    /// Initializes all cells with a temporary default terrain.
    /// Biome generation will overwrite terrain data later.
    /// </summary>
    private void InitializeGrid(){
        cells = TileManager.GetAllGridCells();

        surfaceLevels.Clear();
        foreach (Vector3Int position in cells.Keys)
            RaiseSurfaceLevel(position);
    }

    private void RaiseSurfaceLevel(Vector3Int position){
        Vector2Int column = new Vector2Int(position.x, position.y);
        if (!surfaceLevels.TryGetValue(column, out int level) || position.z > level)
            surfaceLevels[column] = position.z;
    }

    // Remove may cause surface level change.
    private void RefreshSurfaceLevel(Vector2Int column){
        surfaceLevels.Remove(column);
        foreach (Vector3Int position in cells.Keys)
            if (position.x == column.x && position.y == column.y)
                RaiseSurfaceLevel(position);
    }
    
    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(this);
            return;
        }

        Instance = this;
        InitializeGrid();
    }

    private void OnDestroy(){
        if (Instance == this) Instance = null;
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell)
        => cells.TryGetValue(pos, out cell);

    public bool TryGetPlacedObject(Vector3Int pos, out GameObject placedObject)
        => placedObjects.TryGetValue(pos, out placedObject);
    
    // Function for placing and remove grids 
    public bool IsExistCell(Vector3Int position){ 
        return cells.ContainsKey(position); 
    }

    public bool IsCellBlocked(Vector3Int position){
        return cells.ContainsKey(position) || occupiedCells.Contains(position);
    }

    public void PlaceGrid(Vector3Int position, TerrainType gridType) {
        cells[position] = new GridCell(position, gridType);
        RaiseSurfaceLevel(position);
        TileManager.AddGridTile(position, gridType);
    }

    // simplified it by return if the grid is occupied, since the Structure has a refund when being destroyed.
    public bool RemoveGrid(Vector3Int position){
        if (occupiedCells.Contains(position)) return false;

        cells.Remove(position);
        RefreshSurfaceLevel(new Vector2Int(position.x, position.y));
        TileManager.RemoveGridTile(position);
        return true;
    }

    // Function for placing objects (Not count grid)
    /// <summary>
    /// Checks whether all cells in the specified area are available for placement.
    /// allowWater lets a cell with an existing water tile count as valid ground too,
    /// for structures (like WaterGate) meant to span a water channel.
    /// </summary>
    public bool CanPlace(Vector2Int origin, Vector2Int size, bool allowWater = false){
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++){
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);

                bool hasGround = cells.ContainsKey(pos);
                bool hasWater = allowWater && TileManager != null && TileManager.HasWaterTile(pos);

                if ((!hasGround && !hasWater) || occupiedCells.Contains(pos))
                    return false;
            }
        return true;
    }

    /// <summary>
    /// Marks all cells in the specified area as occupied by the placed object.
    /// </summary>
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

    //Screen to Grid (isometric)
    public Vector2Int WorldToCell(Vector3 worldPosition){
        Vector3Int cell3D = unityGrid.WorldToCell(worldPosition);
        return new Vector2Int(cell3D.x, cell3D.y);
    }

    // Ground is flat at this level for now. use for x y that doesnot process surface level
    private const int k_GroundLevel = 0;
    private const float k_LevelZOffset = 0.5f;

    // Highest ground z in the x y column.
    public int GetSurfaceLevel(Vector2Int column) => surfaceLevels.TryGetValue(column, out int level) ? level : k_GroundLevel;

    public Vector3 CellToWorld(Vector2Int cell){
        // adding 0.5 to both moves it to the middle.
        // We use Interpolated since if we use GetCellCenterWorld it will use z to calculate.
        Vector3 localCenter = unityGrid.CellToLocalInterpolated(new Vector3(cell.x + 0.5f, cell.y + 0.5f, GetSurfaceLevel(cell) - k_LevelZOffset));
        Debug.LogWarning($"[GridManager] SurfaceKLevel : {GetSurfaceLevel(cell)}");
        return unityGrid.LocalToWorld(localCenter);
    }
    private void OnDrawGizmos()
    {
        // i return since we do not need it for now.
        return;
        //Gizmos.color = Color.yellow;

        //Vector3 corner00 = CellToWorld(new Vector2Int(0, 0));
        //Vector3 cornerX0 = CellToWorld(new Vector2Int(mapSizeX, 0));
        //Vector3 corner0Y = CellToWorld(new Vector2Int(0, mapSizeY));
        //Vector3 cornerXY = CellToWorld(new Vector2Int(mapSizeX, mapSizeY));

        //Gizmos.DrawLine(corner00, cornerX0);
        //Gizmos.DrawLine(cornerX0, cornerXY);
        //Gizmos.DrawLine(cornerXY, corner0Y);
        //Gizmos.DrawLine(corner0Y, corner00);
    }

    public IEnumerable<GridCell> GetAllCells() => cells.Values;

    public int MapSizeX => mapSizeX;
    public int MapSizeY => mapSizeY;
    public Grid UnityGrid => unityGrid;

    public Vector3 CellSize => unityGrid.cellSize;

    // returns the cell anchor (bottom vertex of the isometric diamond). you might need to adjust sprite's pivot since each came from different assets.
    public Vector3 GetStructurePlacementPosition(Vector2Int origin)
    {
        return unityGrid.CellToWorld(new Vector3Int(origin.x, origin.y, GetSurfaceLevel(origin)));
    }
}
