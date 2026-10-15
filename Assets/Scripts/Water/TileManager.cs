using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Water;
using Hydrosphere.Utility;
using Hydrosphere.GridSystem;
using Hydrosphere.Rendering;

namespace Hydrosphere.Tilemaps
{
    // Job list and display name for UI
    public class TileManager : MonoBehaviour
    {
        private const int k_BedrockElevation = -1; // Unremovable base layer, filled under the whole map at start
        private const int k_MinElevation = k_BedrockElevation;
        private const int k_MaxElevation = 10;
        private const int k_NoSurface = k_MinElevation - 1; // GetSurfaceHeight result for a column with no blocks at all

        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private Tilemap _gridTilemap;
        [SerializeField] private WorldTileRenderer _worldTileRenderer;

        // tile data
        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles;
        [SerializeField] private TerrainTilePalette _terrainPalette; // Leave empty to use the shared default from Resources

        public WaterManager WaterManager;

        // Raised whenever blocks are added to or removed from a column.
        public event Action<Vector2Int> ColumnChanged;

        // Single source of truth for elevation bounds — other scripts read these instead of keeping their own constants
        public int MinElevation => k_MinElevation;
        public int MaxElevation => k_MaxElevation;
        public int BedrockElevation => k_BedrockElevation;

        public List<TileBase> WaterTiles => _waterTiles;

        // Kept for existing callers — return the Surface variant
        public TileBase ClayTile => GetTerrainTile(TerrainType.Clay, true);
        public TileBase LoamTile => GetTerrainTile(TerrainType.Loam, true);
        public TileBase SandyTile => GetTerrainTile(TerrainType.Sandy, true);
        public TileBase ConcreteTile => GetTerrainTile(TerrainType.Concrete, true);

        // Resolved lazily so edit-mode tools (no Awake) also get the default palette.
        private TerrainTilePalette TerrainPalette
        {
            get
            {
                if (_terrainPalette == null)
                    _terrainPalette = TerrainTilePalette.LoadDefault();
                return _terrainPalette;
            }
        }

        // Grid Functions

        public TileBase GetTerrainTile(TerrainType terrain, bool useSurface)
            => TerrainPalette.GetTile(terrain, useSurface);

        private TerrainType? TileBaseToTerrainType(TileBase tile)
            => TerrainPalette.GetTerrainType(tile);

        private void RaiseColumnChanged(Vector3Int position)
            => ColumnChanged?.Invoke(new Vector2Int(position.x, position.y));

        public Dictionary<Vector3Int, GridCell> GetAllGridCells()
        {
            Dictionary<Vector3Int, GridCell> cellDicts = new Dictionary<Vector3Int, GridCell>();

            _gridTilemap.CompressBounds();
            BoundsInt bounds = _gridTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                TileBase currentTile = _gridTilemap.GetTile(position);

                if (currentTile != null)
                {
                    TerrainType? tileType = TileBaseToTerrainType(currentTile);

                    if (tileType.HasValue)
                        cellDicts[position] = new GridCell(position, tileType.Value);
                }
            }

            return cellDicts;
        }

        // Runtime placement. Defaults to bare soil — placed/filled ground has no grass.
        public void AddGridTile(Vector3Int position, TerrainType gridType, bool useSurface = false)
        {
            _gridTilemap.SetTile(position, GetTerrainTile(gridType, useSurface));
            RaiseColumnChanged(position);
            WaterManager.TriggerWaterFlow(); // TODO: move to a ColumnChanged listener when terrain/water are decoupled
        }

        public void RemoveGridTile(Vector3Int position)
        {
            _gridTilemap.SetTile(position, null);
            RaiseColumnChanged(position);
            WaterManager.TriggerWaterFlow(); // TODO: move to a ColumnChanged listener when terrain/water are decoupled
        }

        // Water Functions
        public HashSet<Vector3Int> GetAllWaterCells()
        {
            HashSet<Vector3Int> cellSets = new HashSet<Vector3Int>();

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (_waterTilemap.HasTile(position))
                {
                    cellSets.Add(position);
                }
            }

            return cellSets;
        }

        public HashSet<Vector3Int> GetWaterBoundCells()
        {
            HashSet<Vector3Int> boundarySets = new HashSet<Vector3Int>();

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (!_waterTilemap.HasTile(position))
                    continue;
                // check neighbor if any was empty -> is bound
                foreach (Vector3Int direction in TileDirection.HorizontalDirections)
                {
                    if (!_waterTilemap.HasTile(position + direction))
                    {
                        boundarySets.Add(position);
                        break;
                    }
                }
            }

            return boundarySets;
        }

        public void UpdateWaterTile(Vector3Int position, float waterAmount)
        {
            TileBase waterTile;

            // Exceed per block waater
            if (waterAmount > 1) waterTile = _waterTiles[_waterTiles.Count - 1];
            else
            {
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
                waterTile = _waterTiles[index];
            }

            // get water sprite reference from amount
            _waterTilemap.SetTile(position, waterTile);
        }

        public void RemoveWaterTile(Vector3Int position)
        {
            _waterTilemap.SetTile(position, null);
        }

        public bool TileExist(Vector3Int position)
        {
            return _waterTilemap.HasTile(position) || _gridTilemap.HasTile(position);
        }

        public bool HasWaterTile(Vector3Int position)
        {
            return _waterTilemap.HasTile(position);
        }

        // elevation

        public bool HasGridTile(Vector3Int position) => _gridTilemap.HasTile(position);

        // Highest block in the column; bedrock-only columns return BedrockElevation, empty columns go below it.
        public int GetSurfaceHeight(Vector2Int column)
        {
            int highest = k_NoSurface;
            for (int z = k_MinElevation; z <= k_MaxElevation; z++)
                if (HasGridTile(new Vector3Int(column.x, column.y, z)))
                    highest = z;
            return highest;
        }

        // Every block can be removed except bedrock.
        public bool CanRemoveBlock(Vector2Int column) => GetSurfaceHeight(column) > k_BedrockElevation;

        // Blocks only stack on top of bedrock, so columns without it (outside the map) can't be built on.
        // A block must not overlap a water cell.
        public bool CanPlaceBlock(Vector2Int column)
        {
            int height = GetSurfaceHeight(column);
            if (height < k_BedrockElevation || height >= k_MaxElevation) return false;

            return !_worldTileRenderer.HasWaterTile(new Vector3Int(column.x, column.y, height + 1));
        }

        // Removes the top block. The block below becomes the new top and turns into bare soil.
        public bool RemoveBlock(Vector2Int column)
        {
            if (!CanRemoveBlock(column)) return false;

            int height = GetSurfaceHeight(column);
            SetTileVariant(new Vector3Int(column.x, column.y, height - 1), useSurface: false);
            RemoveGridTile(new Vector3Int(column.x, column.y, height));
            return true;
        }

        // Places a bare-soil block on top. The old top gets buried, so it turns into bare soil too.
        public bool PlaceBlock(Vector2Int column, TerrainType terrain)
        {
            if (!CanPlaceBlock(column)) return false;

            int height = GetSurfaceHeight(column);
            SetTileVariant(new Vector3Int(column.x, column.y, height), useSurface: false);
            AddGridTile(new Vector3Int(column.x, column.y, height + 1), terrain, useSurface: false);
            return true;
        }

        // Puts a bedrock tile under every column in the area that doesn't have one yet.
        // Called once at start, before the grid reads its cells, so no ColumnChanged or water update is needed.
        public void FillBedrock(RectInt area)
        {
            TileBase bedrock = GetTerrainTile(TerrainType.Bedrock, false);

            foreach (Vector2Int column in area.allPositionsWithin)
            {
                var position = new Vector3Int(column.x, column.y, k_BedrockElevation);
                if (!_gridTilemap.HasTile(position))
                    _gridTilemap.SetTile(position, bedrock);
            }
        }

        // Swaps a block between its Surface (grass) and Exposed (bare soil) tile.
        // Terrain type is unchanged, so no ColumnChanged is raised.
        public void SetTileVariant(Vector3Int position, bool useSurface)
        {
            TerrainType? terrain = GetTerrainAt(position);
            if (terrain.HasValue)
                _gridTilemap.SetTile(position, GetTerrainTile(terrain.Value, useSurface));
        }

        public HashSet<Vector2Int> GetAllGridColumns()
        {
            HashSet<Vector2Int> columns = new HashSet<Vector2Int>();
            _gridTilemap.CompressBounds();
            BoundsInt bounds = _gridTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
                if (HasGridTile(position))
                    columns.Add(new Vector2Int(position.x, position.y));

            return columns;
        }

        public TerrainType? GetTerrainAt(Vector3Int position)
        {
            TileBase tile = _gridTilemap.GetTile(position);
            return tile != null ? TileBaseToTerrainType(tile) : null;
        }

        // Sets a grid tile without triggering water flow — safe to call outside Play mode.
        // Defaults to Surface because generators use this for the top block.
        public void SetGridTileEditModeSafe(Vector3Int position, TerrainType terrain, bool useSurface = true)
        {
            _gridTilemap.SetTile(position, GetTerrainTile(terrain, useSurface));
            RaiseColumnChanged(position);
        }

        // Removes a grid tile without triggering water flow — edit-mode safe.
        public void RemoveGridTileEditModeSafe(Vector3Int position)
        {
            _gridTilemap.SetTile(position, null);
            RaiseColumnChanged(position);
        }

        // Removes a water tile directly — edit-mode safe (no coroutine involved).
        public void ClearWaterTileEditModeSafe(Vector3Int position)
        {
            _waterTilemap.SetTile(position, null);
        }

        public BoundsInt GridTilemapBounds()
        {
            _gridTilemap.CompressBounds();
            return _gridTilemap.cellBounds;
        }

        public BoundsInt WaterTilemapBounds()
        {
            _waterTilemap.CompressBounds();
            return _waterTilemap.cellBounds;
        }

        // Sets a water tile directly by amount — edit-mode safe (no coroutine).
        public void SetWaterTileEditModeSafe(Vector3Int position, float waterAmount = 1f)
        {
            UpdateWaterTile(position, waterAmount);
        }
    }
}