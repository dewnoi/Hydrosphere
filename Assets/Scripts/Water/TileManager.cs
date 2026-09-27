using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Water;
using Hydrosphere.Utility;

namespace Hydrosphere.Tilemaps
{
    // Both tile variants of one soil type. Grass is a surface cover, not a soil type:
    // Surface = original generated ground (grass), Exposed = bare soil (dug, filled, or buried).
    [System.Serializable]
    public struct TerrainTiles
    {
        public TerrainType Type;
        public TileBase Surface;
        public TileBase Exposed;
    }

    // Job list and display name for UI
    public class TileManager : MonoBehaviour
    {
        private const int k_MinElevation = 0;
        private const int k_MaxElevation = 10;

        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private Tilemap _gridTilemap;

        // tile data
        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles;
        [SerializeField] private TerrainTiles[] _terrainTiles;

        public WaterManager WaterManager;
        public TerrainRenderer TerrainRenderer;

        // Raised whenever blocks are added to or removed from a column.
        public event Action<Vector2Int> ColumnChanged;

        // Single source of truth for elevation bounds — other scripts read these instead of keeping their own constants
        public int MinElevation => k_MinElevation;
        public int MaxElevation => k_MaxElevation;

        public List<TileBase> WaterTiles => _waterTiles;

        // Kept for existing callers — return the Surface variant
        public TileBase ClayTile => GetTerrainTile(TerrainType.Clay, true);
        public TileBase LoamTile => GetTerrainTile(TerrainType.Loam, true);
        public TileBase SandyTile => GetTerrainTile(TerrainType.Sandy, true);
        public TileBase ConcreteTile => GetTerrainTile(TerrainType.Concrete, true);

        // Grid Functions

        // Returns the tile for a soil type. Falls back to the other variant if one is unassigned.
        public TileBase GetTerrainTile(TerrainType terrain, bool surface)
        {
            foreach (TerrainTiles set in _terrainTiles)
            {
                if (set.Type != terrain) continue;
                if (surface) return set.Surface != null ? set.Surface : set.Exposed;
                return set.Exposed != null ? set.Exposed : set.Surface;
            }
            return null;
        }

        private TerrainType? TileBaseToTerrainType(TileBase tile)
        {
            if (tile == null) return null;

            foreach (TerrainTiles set in _terrainTiles)
                if (tile == set.Surface || tile == set.Exposed)
                    return set.Type;

            return null;
        }

        // True if the tile at this position is a Surface (grass) variant.
        public bool IsSurfaceTile(Vector3Int position)
        {
            TileBase tile = _gridTilemap.GetTile(position);
            if (tile == null) return false;

            foreach (TerrainTiles set in _terrainTiles)
                if (tile == set.Surface && set.Surface != set.Exposed)
                    return true;

            return false;
        }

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
        public void AddGridTile(Vector3Int position, TerrainType gridType, bool surface = false)
        {
            _gridTilemap.SetTile(position, GetTerrainTile(gridType, surface));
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

        public int GetSurfaceHeight(Vector2Int column)
        {
            int highest = -1;
            for (int z = k_MinElevation; z <= k_MaxElevation; z++)
                if (HasGridTile(new Vector3Int(column.x, column.y, z)))
                    highest = z;
            return highest;
        }

        // Removes the top block. z=0 is the floor and cannot be dug.
        // The newly exposed block becomes bare soil, even if it was never re-rendered after generation.
        public bool ExcavateColumn(Vector2Int column)
        {
            int height = GetSurfaceHeight(column);
            if (height <= k_MinElevation) return false;

            RemoveGridTile(new Vector3Int(column.x, column.y, height));

            Vector3Int newTop = new Vector3Int(column.x, column.y, height - 1);
            TerrainType? terrain = GetTerrainAt(newTop);
            if (terrain.HasValue)
                _gridTilemap.SetTile(newTop, GetTerrainTile(terrain.Value, false)); // Variant only; terrain type unchanged, no event needed

            TerrainRenderer?.RenderColumn(column);
            return true;
        }

        // Adds a bare-soil block on top. The old top gets buried and re-rendered as bare soil.
        public bool ElevateColumn(Vector2Int column, TerrainType terrain)
        {
            int height = GetSurfaceHeight(column);
            if (height >= k_MaxElevation) return false;
            AddGridTile(new Vector3Int(column.x, column.y, height + 1), terrain, surface: false);
            TerrainRenderer?.RenderColumn(column);
            return true;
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
        // Defaults to Surface because generators use this; the renderer turns blocks below the top into bare soil.
        public void SetGridTileEditModeSafe(Vector3Int position, TerrainType terrain, bool surface = true)
        {
            _gridTilemap.SetTile(position, GetTerrainTile(terrain, surface));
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