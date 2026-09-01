using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Water;

namespace Hydrosphere.Tilemaps
{
    // Job list and display name for UI
    public class TileManager: MonoBehaviour{
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] public Tilemap _gridTilemap;
    
        // tile data
        [Header("Tile References")]
        [SerializeField] public TileBase WaterTile; 
        [SerializeField] private TileBase ClayTile;
        [SerializeField] private TileBase LoamTile;
        [SerializeField] private TileBase SandyTile;
        [SerializeField] private TileBase ConcreteTile;

        public WaterManager WaterManager; 

        // Grid Functions
        private TileBase TerrainTypeToTileBase(TerrainType terrain){ 
            TileBase tile = terrain switch
            {
                TerrainType.Clay => ClayTile,
                TerrainType.Loam => LoamTile,
                TerrainType.Sandy => SandyTile,
                TerrainType.Water => WaterTile,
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

            Vector3Int[] directions = new Vector3Int[] {
                Vector3Int.up,
                Vector3Int.down,
                Vector3Int.left,
                Vector3Int.right
            };

            foreach (Vector3Int position in bounds.allPositionsWithin) {
                if (!_waterTilemap.HasTile(position)) 
                    continue;
                // check neighbor if any was empty -> is bound
                foreach (Vector3Int direction in directions){
                    if (!_waterTilemap.HasTile(position + direction)) {
                        boundarySets.Add(position);
                        break;
                    }
                }
            }

            return boundarySets; 
        }

        public void AddWaterTile(Vector3Int position){
            _waterTilemap.SetTile(position, WaterTile); 
        }

        public bool TileExist(Vector3Int position){ 
            return _waterTilemap.GetTile(position) || _gridTilemap.GetTile(position);
        }
    }
}