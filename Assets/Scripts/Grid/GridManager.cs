using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;

namespace Hydrosphere.GridSystem
{
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private Grid _unityGrid;
        [SerializeField] private int _mapSizeX = 20;
        [SerializeField] private int _mapSizeY = 20;

        // How many times per level the view ray is checked when picking a column with the mouse
        [SerializeField, Min(1)] private int _pickStepsPerLevel = 4;

        private Dictionary<Vector3Int, GridCell> _cells = new Dictionary<Vector3Int, GridCell>();  // All cells occupied by the same structure reference the same GameObject
        private readonly HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>(); // Kept separate from GridCell because occupancy is placement state, while GridCell stores terrain-related data.
        private readonly Dictionary<Vector3Int, GameObject> _placedObjects = new Dictionary<Vector3Int, GameObject>(); // Stores a reference to the placed GameObject so it can be destroyed on removal.

        // Raised after a column's cells are up to date (ground or a structure changed).
        // Listen to this instead of TileManager.ColumnChanged.
        public event Action<Vector2Int> CellsChanged;

        private RectInt _mapArea; // Columns the player can interact with, taken from the ground painted in the scene

        private static TileManager TileManager => TileManager.Instance;

        // Raised just before a block is taken out of a cell, or changes type.
        public event System.Action<GridCell> BlockRemoving;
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

        public RectInt MapArea => _mapArea;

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

        // Re-reads the ground of one column from the tilemap. Water in the same cells is kept.
        private void RefreshColumn(Vector2Int column)
        {
            for (int z = TileManager.MinElevation; z <= TileManager.MaxElevation; z++)
            {
                var pos = new Vector3Int(column.x, column.y, z);
                TerrainType? terrain = TileManager.GetTerrainAt(pos);

                _cells.TryGetValue(pos, out GridCell existing);

                if (!terrain.HasValue)
                {
                    if (existing == null) continue;

                    // Moisture back to air before clear cell.
                    if (existing.HasTerrain)
                        BlockRemoving?.Invoke(existing);

                    existing.ClearTerrain();
                    RemoveCellIfEmpty(pos);
                    continue;
                }

                if (existing == null)
                {
                    _cells[pos] = new GridCell(pos, terrain.Value);
                    continue;
                }

                // Remove moisture to air first and change type of that tile.
                if (!existing.HasTerrain || existing.Terrain != terrain.Value)
                {
                    if (existing.HasTerrain) BlockRemoving?.Invoke(existing);
                    existing.SetTerrain(terrain.Value);
                }     
            }

            CellsChanged?.Invoke(column);
        }

        public bool TryGetCell(Vector3Int pos, out GridCell cell)
            => _cells.TryGetValue(pos, out cell);

        public IEnumerable<GridCell> GetAllCells() => _cells.Values;

        // Read-only view for the water flow, which looks up neighbors every tick.
        public IReadOnlyDictionary<Vector3Int, GridCell> Cells => _cells;

        // True only if there is a ground block here. Water-only cells don't count.
        public bool HasTerrain(Vector3Int pos)
        {
            return _cells.TryGetValue(pos, out GridCell cell) && cell.HasTerrain;
        }

        // Write path only: returns the cell at pos, adding an empty one if there is none yet.
        // Use TryGetCell to read, so reading never adds cells.
        public GridCell EnsureCell(Vector3Int pos)
        {
            if (!_cells.TryGetValue(pos, out GridCell cell))
            {
                cell = new GridCell(pos);
                _cells[pos] = cell;
            }

            return cell;
        }

        // Ground and top height of a column in one scan from the top down.
        // The first filled cell is the top; the first ground cell is the ground, and the scan stops there.
        // Water fills the empty cell above the ground, so a water cell at z is level with a ground block at z.
        // Bedrock-only columns have Ground = BedrockElevation; missing heights are TileManager.NoSurface.
        public ColumnHeights GetColumnHeights(Vector2Int column)
        {
            int top = TileManager.NoSurface;

            for (int z = TileManager.MaxElevation; z >= TileManager.MinElevation; z--)
            {
                if (!_cells.TryGetValue(new Vector3Int(column.x, column.y, z), out GridCell cell) || cell.IsEmpty)
                    continue;

                if (top == TileManager.NoSurface)
                    top = z;

                if (cell.HasTerrain)
                    return new ColumnHeights(z, top);
            }

            return new ColumnHeights(TileManager.NoSurface, top);
        }

        // Highest ground block in the column, ignoring water. For callers that only need the ground.
        public int GetGroundHeight(Vector2Int column) => GetColumnHeights(column).Ground;

        public int GetTopHeight(Vector2Int column) => GetColumnHeights(column).Top; 

        // Remove the cell once it holds neither ground nor water.
        public void RemoveCellIfEmpty(Vector3Int pos)
        {
            if (_cells.TryGetValue(pos, out GridCell cell) && cell.IsEmpty)
            {
                _cells.Remove(pos);
            }
        }

        public bool TryGetPlacedObject(Vector3Int pos, out GameObject placedObject)
            => _placedObjects.TryGetValue(pos, out placedObject);

        public bool IsCellBlocked(Vector3Int position)
        {
            return HasTerrain(position) || _occupiedCells.Contains(position);
        }

        public bool IsCellOccupied(Vector3Int position) => _occupiedCells.Contains(position);

        // All block edit rules live here; TileManager only applies the edit.
        // _cells is updated by RefreshColumn when TileManager raises ColumnChanged.

        // Inside the map and no structure on the top block, so a structure is never buried or left floating.
        // Takes the surface height so callers only scan the column once.
        private bool CanEditColumn(Vector2Int column, int surfaceHeight)
            => IsInsideMap(column) && !_occupiedCells.Contains(new Vector3Int(column.x, column.y, surfaceHeight));

        // Blocks stack on bedrock (columns without it are outside the map), stay under the height limit,
        // and can't go into a flooded column.
        public bool CanPlaceBlock(Vector2Int column)
        {
            ColumnHeights heights = GetColumnHeights(column);
            if (!CanEditColumn(column, heights.Ground)) return false;
            if (heights.Ground < TileManager.BedrockElevation || heights.Ground >= TileManager.MaxElevation) return false;

            return !heights.IsFlooded;
        }

        // Every block can be removed except bedrock, and not while water sits on top of it.
        public bool CanRemoveBlock(Vector2Int column)
        {
            ColumnHeights heights = GetColumnHeights(column);
            if (!CanEditColumn(column, heights.Ground) || heights.Ground <= TileManager.BedrockElevation) return false;

            return !heights.IsFlooded;
        }

        // Places a block on top of the column; an empty column gets its floor block at ground level.
        public bool PlaceBlock(Vector2Int column, TerrainType terrain)
        {
            if (!CanPlaceBlock(column)) return false;

            TileManager.PlaceBlock(column, GetGroundHeight(column), terrain);
            return true;
        }

        // Removes the top block of the column; bedrock is never removed.
        public bool RemoveBlock(Vector2Int column)
        {
            if (!CanRemoveBlock(column)) return false;

            TileManager.RemoveBlock(column, GetGroundHeight(column));
            return true;
        }

        public bool IsSurfaceOccupied(Vector2Int column)
            => _occupiedCells.Contains(new Vector3Int(column.x, column.y, GetGroundHeight(column)));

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

                    ColumnHeights heights = GetColumnHeights(column);
                    var pos = new Vector3Int(column.x, column.y, heights.Ground);

                    if (heights.Top < TileManager.GroundElevation || _occupiedCells.Contains(pos))
                        return false;

                    if (heights.IsFlooded && !allowWater)
                        return false;

                    // Ground and water count the same: the top filled cell sets the column's height.
                    if (requiredHeight == null)
                        requiredHeight = heights.Top;
                    else if (heights.Top != requiredHeight)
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
                    int surfaceHeight = GetGroundHeight(column);
                    var pos = new Vector3Int(column.x, column.y, surfaceHeight);
                    _occupiedCells.Add(pos);
                    _placedObjects[pos] = placedObject;
                    CellsChanged?.Invoke(column);
                }
        }

        public void Remove(Vector2Int origin, Vector2Int size)
        {
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                {
                    var column = new Vector2Int(origin.x + x, origin.y + y);
                    int surfaceHeight = GetGroundHeight(column);
                    var pos = new Vector3Int(column.x, column.y, surfaceHeight);
                    _occupiedCells.Remove(pos);

                    if (_placedObjects.TryGetValue(pos, out GameObject obj))
                    {
                        if (obj != null) Destroy(obj);
                        _placedObjects.Remove(pos);
                    }

                    CellsChanged?.Invoke(column);
                }
        }

        private const float k_CellCenterOffset = 0.5f;
        private const float k_SideHitMargin = 0.0001f;

        // Screen/world position to the column the mouse is visually over (top face or side).
        public Vector2Int WorldToCell(Vector3 worldPosition) => Pick(worldPosition).Column;

        public CellHit Pick(Vector3 worldPosition)
        {
            int steps = Mathf.Max(1, _pickStepsPerLevel);
            int totalSteps = (TileManager.MaxElevation - TileManager.MinElevation) * steps;
            Vector2Int previous = default;
            float previousLevel = 0f;
            bool hasPrevious = false;

            for (int i = totalSteps; i >= 0; i--)
            {
                float level = TileManager.MinElevation + (float)i / steps;
                Vector2Int column = WorldToCellAtLevel(worldPosition, level);

                if (hasPrevious && column.x != previous.x && column.y != previous.y)
                {
                    Vector2 inCell = WorldToCellFloatAtLevel(worldPosition, previousLevel);
                    bool crossesXFirst = inCell.x - Mathf.Floor(inCell.x) > inCell.y - Mathf.Floor(inCell.y);
                    Vector2Int between = crossesXFirst
                        ? new Vector2Int(previous.x + 1, previous.y)
                        : new Vector2Int(previous.x, previous.y + 1);

                    int betweenTop = GetTopHeight(between);
                    if (betweenTop > level + k_SideHitMargin)
                        return CreateSideHit(between, previous, betweenTop, level);

                    previous = between;
                }

                int top = GetTopHeight(column);

                if (top >= level)
                {
                    bool hitSide = top > level + k_SideHitMargin;

                    if (!hitSide || !hasPrevious || previous == column)
                        return new CellHit(column, CellFace.Z, top, column);

                    return CreateSideHit(column, previous, top, level);
                }

                previous = column;
                previousLevel = level;
                hasPrevious = true;
            }

            // Nothing hit
            Vector2Int floor = WorldToCellAtLevel(worldPosition, TileManager.MinElevation);
            return new CellHit(floor, CellFace.Z, TileManager.MinElevation, floor);
        }

        private CellHit CreateSideHit(Vector2Int column, Vector2Int from, int top, float level)
        {
            int hitLevel = Mathf.Min(top, Mathf.FloorToInt(level + k_SideHitMargin) + 1);
            CellFace face = from.x < column.x ? CellFace.X : CellFace.Y;

            return new CellHit(column, face, hitLevel, from);
        }

        // Corners of the side face that was hit,
        public void GetFaceCorners(CellHit hit, out Vector3 topA, out Vector3 topB, out Vector3 bottomB, out Vector3 bottomA)
        {
            Vector2Int column = hit.Column;
            bool faceX = hit.Face == CellFace.X;

            int cornerAx = column.x;
            int cornerAy = column.y;
            int cornerBx = faceX ? column.x : column.x + 1;
            int cornerBy = faceX ? column.y + 1 : column.y;

            topA = CellCornerToWorld(cornerAx, cornerAy, hit.Level);
            topB = CellCornerToWorld(cornerBx, cornerBy, hit.Level);
            bottomB = CellCornerToWorld(cornerBx, cornerBy, hit.Level - 1);
            bottomA = CellCornerToWorld(cornerAx, cornerAy, hit.Level - 1);
        }

        private Vector3 CellCornerToWorld(int cornerX, int cornerY, float level)
        {
            Vector3 localCorner = _unityGrid.CellToLocalInterpolated(new Vector3(cornerX, cornerY, 0f));
            return _unityGrid.LocalToWorld(localCorner) + GetTopFaceShift(level);
        }

        // The column under the position for something standing on ground of the given height.
        // Unlike WorldToCell, a taller column in front of it is ignored.
        public Vector2Int WorldToCellAtHeight(Vector3 worldPosition, int groundHeight)
            => WorldToCellAtLevel(worldPosition, groundHeight);

        private Vector2Int WorldToCellAtLevel(Vector3 worldPosition, float level)
        {
            Vector3Int cell = _unityGrid.WorldToCell(worldPosition - GetTopFaceShift(level));
            return new Vector2Int(cell.x, cell.y);
        }

        private Vector2 WorldToCellFloatAtLevel(Vector3 worldPosition, float level)
        {
            Vector3 local = _unityGrid.WorldToLocal(worldPosition - GetTopFaceShift(level));
            Vector3 cell = _unityGrid.LocalToCellInterpolated(local);
            return new Vector2(cell.x, cell.y);
        }

        // The column whose top face the position is on. False over the side of a column, or off the ground.
        public bool TryGetStandingCell(Vector3 worldPosition, out Vector2Int column)
        {
            for (int h = TileManager.MaxElevation; h >= TileManager.MinElevation; h--)
            {
                column = WorldToCellAtHeight(worldPosition, h);

                if (GetGroundHeight(column) == h)
                    return true;
            }

            column = default;
            return false;
        }

        // Center of the column's top face. An empty column uses the floor height.
        public Vector3 CellToWorld(Vector2Int cell)
        {
            int surfaceHeight = TileManager != null ? Mathf.Max(TileManager.MinElevation, GetGroundHeight(cell)) : 0;
            return CellToWorldAtHeight(cell, surfaceHeight);
        }

        // Center of the top face of a block at the given height in the column.
        public Vector3 CellToWorldAtHeight(Vector2Int cell, int height)
        {
            Vector3 localCenter = _unityGrid.CellToLocalInterpolated(
                new Vector3(cell.x + k_CellCenterOffset, cell.y + k_CellCenterOffset, 0f));
            return _unityGrid.LocalToWorld(localCenter) + GetTopFaceShift(height);
        }

        // Height of the column's surface: the water top if flooded, otherwise the ground.
        public int GetSurfaceHeight(Vector2Int column)
        {
            int top = GetColumnHeights(column).Top;
            return TileManager != null ? Mathf.Max(TileManager.MinElevation, top) : 0;
        }

        public Vector3 CellToWorld(Vector3Int cell3D) => _unityGrid.CellToWorld(cell3D);

        // Screen-space (x, y) shift from the z=0 cell center to the top face of a block stacked at the given height.
        // With the tile anchor at (0.5, 0.5), the cell center at a level lines up with that block's top face.
        // Shared by WorldToCell and CellToWorld(Vector2Int), so the picked column always matches the cursor drawn on it.
        // The z part is dropped: with this layout, WorldToCell reads world z as height and would apply the shift a second time.
        private Vector3 GetTopFaceShift(float height)
        {
            Vector3 perLevel = _unityGrid.CellToWorld(new Vector3Int(0, 0, 1)) - _unityGrid.CellToWorld(Vector3Int.zero);
            return new Vector3(perLevel.x * height, perLevel.y * height, 0f);
        }

        public int MapSizeX => _mapSizeX;
        public int MapSizeY => _mapSizeY;
        public Grid UnityGrid => _unityGrid;

        public Vector3 CellSize => _unityGrid.cellSize;

        // Structure anchor on top of the column's surface (CanPlace guarantees a flat footprint).
        public Vector3 CellToWorldWithZ(Vector2Int origin)
        {
            int surfaceHeight = Mathf.Max(TileManager.MinElevation, GetGroundHeight(origin));
            
            return _unityGrid.CellToWorld(new Vector3Int(origin.x, origin.y, surfaceHeight));
        }

        public Vector3 CellToStructurePosition(Vector2Int origin)
            => CellToWorldWithZ(origin) + SortingLayers.StructureOffset; 
    }
}