using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WaterGenerating waterGenerator; 
        [SerializeField] private Dictionary<Vector3Int, WaterCell> waterDictionary;
    
        public Tilemap WaterTilemap;
        public Tile WaterTile; 
        public WaterGenerating WaterGenerator => waterGenerator; 

        public WaterManager(){ 
            waterDictionary = new Dictionary<Vector3Int, WaterCell>();
        }

        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
            waterGenerator.Enable(); 
            Debug.Log("Water flow success!");
        }

        public HashSet<Vector3Int> GetAllWaterCells(){ 
            HashSet<Vector3Int> cellSets = new HashSet<Vector3Int>(); 

            WaterTilemap.CompressBounds();
            BoundsInt bounds = WaterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin) {
                if (WaterTilemap.HasTile(position)) {
                    cellSets.Add(position);
                }
            }

            return cellSets; 
        }

        public HashSet<Vector3Int> GetWaterBoundCells(){ 
            HashSet<Vector3Int> boundarySets = new HashSet<Vector3Int>(); 

            WaterTilemap.CompressBounds();
            BoundsInt bounds = WaterTilemap.cellBounds;

            Vector3Int[] directions = new Vector3Int[] {
                Vector3Int.up,
                Vector3Int.down,
                Vector3Int.left,
                Vector3Int.right
            };

            foreach (Vector3Int position in bounds.allPositionsWithin) {
                if (!WaterTilemap.HasTile(position)) 
                    continue;
                // check neighbor if any was empty -> is bound
                foreach (Vector3Int direction in directions){
                    if (WaterTilemap.HasTile(position + direction)) {
                        boundarySets.Add(position);
                        break;
                    }
                }
            }

            return boundarySets; 
        }

        protected internal void SetWaterTile(Vector3Int position){
            WaterTilemap.SetTile(position, WaterTile); 
            waterDictionary[position] = new WaterCell(); 
        }

        public bool Get(Vector3Int position){
            return WaterTilemap.GetTile(position); 
        }


    }
}