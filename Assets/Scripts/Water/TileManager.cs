using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Water;
using Hydrosphere.Utility;

namespace Hydrosphere.Tilemaps
{
    // Job list and display name for UI
    public class TileManager : MonoBehaviour
    {
        private const int k_MinElevation = 0;
        private const int k_MaxElevation = 10;

        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private Tilemap _gridTilemap;

        // tile data
        [Header("Tile References")]
<<<<<<< HEAD
<<<<<<< HEAD
        [SerializeField] private List<TileBase> _waterTiles;
=======
=======
>>>>>>> 26f9491 (feat: Inflow and outflow water spread system)
<<<<<<< HEAD
        [SerializeField] private List<TileBase> _waterTiles; 
=======
        [SerializeField] private TileBase _waterTile; 
>>>>>>> f2f7ef2 (refactor: fix merge conflict and naming)
<<<<<<< HEAD
>>>>>>> e150fc6 (refactor: fix merge conflict and naming)
=======
=======
        [SerializeField] private List<TileBase> _waterTiles; 
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
>>>>>>> 26f9491 (feat: Inflow and outflow water spread system)
        [SerializeField] private TileBase _clayTile;
        [SerializeField] private TileBase _loamTile;
        [SerializeField] private TileBase _sandyTile;
        [SerializeField] private TileBase _concreteTile;

        public WaterManager WaterManager;
        public TerrainRenderer TerrainRenderer;

<<<<<<< HEAD
<<<<<<< HEAD
        public List<TileBase> WaterTiles => _waterTiles;
=======
        public TileBase WaterTile => _waterTile;
>>>>>>> f2f7ef2 (refactor: fix merge conflict and naming)
=======
        public List<TileBase> WaterTiles => _waterTiles;
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        public TileBase ClayTile => _clayTile;
        public TileBase LoamTile => _loamTile;
        public TileBase SandyTile => _sandyTile;
        public TileBase ConcreteTile => _concreteTile;

        // Grid Functions
        private TileBase TerrainTypeToTileBase(TerrainType terrain)
        {
            TileBase tile = terrain switch
            {
                TerrainType.Clay => ClayTile,
                TerrainType.Loam => LoamTile,
                TerrainType.Sandy => SandyTile,
                TerrainType.Concrete => ConcreteTile,
                _ => null
            };

            return tile;
        }

        private TerrainType? TileBaseToTerrainType(TileBase tile)
        {
            TerrainType? terrain = tile switch
            {
                var t when t == ClayTile => TerrainType.Clay,
                var t when t == LoamTile => TerrainType.Loam,
                var t when t == SandyTile => TerrainType.Sandy,
                var t when t == ConcreteTile => TerrainType.Concrete,
                _ => null
            };
            return terrain;
        }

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

        public void AddGridTile(Vector3Int position, TerrainType gridType)
        {
            _gridTilemap.SetTile(position, TerrainTypeToTileBase(gridType));
            WaterManager.TriggerWaterFlow();
        }

        public void RemoveGridTile(Vector3Int position)
        {
            _gridTilemap.SetTile(position, null);
            WaterManager.TriggerWaterFlow();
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
<<<<<<< HEAD
<<<<<<< HEAD
            if (waterAmount > 1) waterTile = _waterTiles[_waterTiles.Count - 1];
            else
            {
=======
=======
>>>>>>> fd6015e (fix bug: Correct waterflow logic)
<<<<<<< HEAD
            if (waterAmount > 1) waterTile = _waterTiles[ _waterTiles.Count - 1];
            else { 
>>>>>>> 26f9491 (feat: Inflow and outflow water spread system)
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
=======
            if (waterAmount > 1) waterTile = ClayTile;
            else { 
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 1);
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
            if (waterAmount > 1) waterTile = _waterTiles[ _waterTiles.Count - 1];
            else { 
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
                waterTile = _waterTiles[index];
            }

            // get water sprite reference from amount
            _waterTilemap.SetTile(position, waterTile);
        }

        public void RemoveWaterTile(Vector3Int position)
        {
            _waterTilemap.SetTile(position, null);
        }
        
        public bool TileExist(Vector3Int position){ 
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

        public bool ExcavateColumn(Vector2Int column)
        {
            int height = GetSurfaceHeight(column);
            if (height <= k_MinElevation) return false;
            RemoveGridTile(new Vector3Int(column.x, column.y, height));
            TerrainRenderer?.RenderColumn(column);
            return true;
        }

        public bool ElevateColumn(Vector2Int column, TerrainType terrain)
        {
            int height = GetSurfaceHeight(column);
            if (height >= k_MaxElevation) return false;
            AddGridTile(new Vector3Int(column.x, column.y, height + 1), terrain);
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

        /// <summary>
        /// Sets a grid tile without triggering water flow — safe to call outside
        /// Play mode (WaterManager relies on coroutines, which only run while playing).
        /// </summary>
        public void SetGridTileEditModeSafe(Vector3Int position, TerrainType terrain)
        {
            _gridTilemap.SetTile(position, TerrainTypeToTileBase(terrain));
        }

        /// <summary>Removes a grid tile without triggering water flow — edit-mode safe.</summary>
        public void RemoveGridTileEditModeSafe(Vector3Int position)
        {
            _gridTilemap.SetTile(position, null);
        }

        /// <summary>Removes a water tile directly — edit-mode safe (no coroutine involved).</summary>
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
        /// <summary>Sets a water tile directly by amount — edit-mode safe (no coroutine).</summary>
        public void SetWaterTileEditModeSafe(Vector3Int position, float waterAmount = 1f)
        {
            UpdateWaterTile(position, waterAmount);
        }
    }
}