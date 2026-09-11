using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Water;
using Hydrosphere.Utility;

namespace Hydrosphere.Tilemaps
{
    // Job list and display name for UI
    public class TileManager: MonoBehaviour{
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private Tilemap _gridTilemap;
    
        // tile data
        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles; 
        [SerializeField] private TileBase _clayTile;
        [SerializeField] private TileBase _loamTile;
        [SerializeField] private TileBase _sandyTile;
        [SerializeField] private TileBase _concreteTile;

        public WaterManager WaterManager; 

        public List<TileBase> WaterTiles => _waterTiles;
        public TileBase ClayTile => _clayTile;
        public TileBase LoamTile => _loamTile;
        public TileBase SandyTile => _sandyTile;
        public TileBase ConcreteTile => _concreteTile;

        // Grid Functions
        private TileBase TerrainTypeToTileBase(TerrainType terrain){ 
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

        private TerrainType? TileBaseToTerrainType(TileBase tile){
            TerrainType? terrain = tile switch 
                        {
                            var t when t == ClayTile     => TerrainType.Clay, 
                            var t when t == LoamTile     => TerrainType.Loam, 
                            var t when t == SandyTile    => TerrainType.Sandy,
                            var t when t == ConcreteTile => TerrainType.Concrete, 
                            _                            => null
                        };
            return terrain; 
        }


        public Dictionary<Vector3Int, GridCell> GetAllGridCells(){ 
                Dictionary<Vector3Int, GridCell> cellDicts = new Dictionary<Vector3Int, GridCell>(); 

                _gridTilemap.CompressBounds();
                BoundsInt bounds = _gridTilemap.cellBounds;

                foreach (Vector3Int position in bounds.allPositionsWithin) {
                    TileBase currentTile = _gridTilemap.GetTile(position);
                    
                    if (currentTile != null) {
                        TerrainType? tileType = TileBaseToTerrainType(currentTile);

                    if (tileType.HasValue)
                        cellDicts[position] = new GridCell(position, tileType.Value);
                    }
                }

                return cellDicts; 
            }
        public void AddGridTile(Vector3Int position, TerrainType gridType){ 
            _gridTilemap.SetTile(position, TerrainTypeToTileBase(gridType));
            WaterManager.TriggerWaterFlow();
        }

        public void RemoveGridTile(Vector3Int position){ 
            _gridTilemap.SetTile(position, null);
            WaterManager.TriggerWaterFlow();
        }

        // Water Functions
        public HashSet<Vector3Int> GetAllWaterCells(){ 
            HashSet<Vector3Int> cellSets = new HashSet<Vector3Int>(); 

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin) {
                if (_waterTilemap.HasTile(position)) {
                    cellSets.Add(position);
                }
            }

            return cellSets; 
        }

        public HashSet<Vector3Int> GetWaterBoundCells(){ 
            HashSet<Vector3Int> boundarySets = new HashSet<Vector3Int>(); 

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin) {
                if (!_waterTilemap.HasTile(position)) 
                    continue;
                // check neighbor if any was empty -> is bound
                foreach (Vector3Int direction in TileDirection.HorizontalDirections){
                    if (!_waterTilemap.HasTile(position + direction)) {
                        boundarySets.Add(position);
                        break;
                    }
                }
            }

            return boundarySets; 
        }

        public void UpdateWaterTile(Vector3Int position, float waterAmount){
            TileBase waterTile;

            // Exceed per block waater
            if (waterAmount > 1) waterTile = _waterTiles[ _waterTiles.Count - 1];
            else { 
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
                waterTile = _waterTiles[index];
            }

            // get water sprite reference from amount
            _waterTilemap.SetTile(position, waterTile); 
        }

        public void RemoveWaterTile(Vector3Int position){
            _waterTilemap.SetTile(position, null);
        }
        
<<<<<<< HEAD
        public bool TileExist(Vector3Int position){
            return _waterTilemap.GetTile(position) || _gridTilemap.GetTile(position);
=======
        public bool TileExist(Vector3Int position){ 
            return _waterTilemap.HasTile(position) || _gridTilemap.HasTile(position);
>>>>>>> a74a724 (kickback: correct water flow logic error)
        }

        public bool HasWaterTile(Vector3Int position){
            return _waterTilemap.HasTile(position);
        }
    }
}