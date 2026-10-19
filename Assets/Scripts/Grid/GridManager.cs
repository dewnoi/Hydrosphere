using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Rendering;

namespace Hydrosphere.GridSystem
{
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private WorldTileRenderer _worldTileRenderer;
        [SerializeField] private Grid _unityGrid;
        [SerializeField] private int _mapSizeX = 20;
        [SerializeField] private int _mapSizeY = 20;

        private Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
        private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
        private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.

        private RectInt _mapArea; // Columns the player can interact with, taken from the ground painted in the scene

        public TileManager TileManager;
        public static GridManager Instance { get; private set; }

        // Fixes the map border to the painted ground, lays bedrock under it,
        // then loads every existing tile once; ColumnChanged keeps it current afterwards.
        private void InitializeGrid()
        {
            BoundsInt ground = TileManager.GridTilemapBounds();
            _mapArea = new RectInt(ground.xMin, ground.yMin, ground.size.x, ground.size.y);

            TileManager.FillBedrock(_mapArea);
            _cells = TileManager.GetAllGridCells();
        }

        // Anything outside the map border can't be placed, removed, or built on.
        public bool IsInsideMap(Vector2Int column) => _mapArea.Contains(column);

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

        // Block edits go through these so a structure is never buried or left floating.
        // _cells is updated by RefreshColumn when TileManager raises ColumnChanged.
        public bool CanPlaceBlock(Vector2Int column)
            => IsInsideMap(column) && !IsSurfaceOccupied(column) && TileManager.CanPlaceBlock(column);

        public bool CanRemoveBlock(Vector2Int column)
            => IsInsideMap(column) && !IsSurfaceOccupied(column) && TileManager.CanRemoveBlock(column);

        // Places a block on top of the column; an empty column gets its z=0 floor block.
        public bool PlaceBlock(Vector2Int column, TerrainType terrain)
            => CanPlaceBlock(column) && TileManager.PlaceBlock(column, terrain);

        // Removes the top block of the column; bedrock is never removed.
        public bool RemoveBlock(Vector2Int column)
            => CanRemoveBlock(column) && TileManager.RemoveBlock(column);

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
                    if (!IsInsideMap(column)) return false;

                    int surfaceHeight = TileManager.GetSurfaceHeight(column);
                    var pos = new Vector3Int(column.x, column.y, surfaceHeight);
                    var waterPos = new Vector3Int(column.x, column.y, surfaceHeight + 1);

                    bool hasGround = surfaceHeight >= 0;
                    bool hasWater = allowWater && _worldTileRenderer != null && _worldTileRenderer.HasWaterTile(waterPos);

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

        private const float k_CellCenterOffset = 0.5f;

        // Screen/world position to the column the mouse is visually over (top face or side).
        // Walks the view ray from the highest level down: at each level's top-face plane, the first column
        // that is at least that tall is the one the ray hits. A tall column in front therefore wins over the ground behind it.
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            for (int h = TileManager.MaxElevation; h >= TileManager.MinElevation; h--)
            {
                Vector3Int candidate = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(h));
                var column = new Vector2Int(candidate.x, candidate.y);

                if (TileManager.GetSurfaceHeight(column) >= h)
                    return column;
            }

            // Nothing hit: fall back to the floor's top face
            Vector3Int floor = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(TileManager.MinElevation));
            return new Vector2Int(floor.x, floor.y);
        }

        // Center of the column's top face. An empty column uses the floor height.
        public Vector3 CellToWorld(Vector2Int cell)
        {
            int surfaceHeight = TileManager != null ? Mathf.Max(TileManager.MinElevation, TileManager.GetSurfaceHeight(cell)) : 0;

            Vector3 localCenter = _unityGrid.CellToLocalInterpolated(
                new Vector3(cell.x + k_CellCenterOffset, cell.y + k_CellCenterOffset, 0f));
            return _unityGrid.LocalToWorld(localCenter) + GetTopFaceShift(surfaceHeight);
        }

        // Center of one block.
        public Vector3 CellToWorld(Vector3Int cell3D) => _unityGrid.GetCellCenterWorld(cell3D);

        // Screen-space (x, y) shift from the z=0 cell center to the top face of a block stacked at the given height.
        // With the tile anchor at (0.5, 0.5), the cell center at a level lines up with that block's top face.
        // Shared by WorldToCell and CellToWorld(Vector2Int), so the picked column always matches the cursor drawn on it.
        // The z part is dropped: with this layout, WorldToCell reads world z as height and would apply the shift a second time.
        private Vector3 GetTopFaceShift(int height)
        {
            Vector3 shift = _unityGrid.CellToWorld(new Vector3Int(0, 0, height)) - _unityGrid.CellToWorld(Vector3Int.zero);
            return new Vector3(shift.x, shift.y, 0f);
        }

        private void OnDrawGizmos()
        {
            if (TileManager == null) return;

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
}
