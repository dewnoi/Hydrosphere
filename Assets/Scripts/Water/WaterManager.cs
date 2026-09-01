using System.Collections;
using System.Collections.Generic;
using UnityEngine;
<<<<<<< HEAD
using Hydrosphere.Tilemaps;
=======
using UnityEngine.Tilemaps;
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
<<<<<<< HEAD
        [SerializeField] private WaterGenerating _waterGenerator; 
        [SerializeField] private Dictionary<Vector3Int, WaterCell> _waterDictionary;
    
        public WaterGenerating WaterGenerator => _waterGenerator; 
        public TileManager TileManager; 
        public bool IsWaterFlow = false;

        private void Awake(){ 
            InitiateWaterManager();
            TriggerWaterFlow();
        }

        public void InitiateWaterManager(){ 
            _waterDictionary = new Dictionary<Vector3Int, WaterCell>();

            // Create and store all existed water tile
            HashSet<Vector3Int> allWaterCells = TileManager.GetAllWaterCells(); 
            foreach (Vector3Int cell in allWaterCells) {
                _waterDictionary[cell] = new WaterCell(); 
            }
=======
        [SerializeField] private WaterGenerating waterGenerator; 
        [SerializeField] private Dictionary<Vector3Int, WaterCell> waterDictionary;
    
        public Tilemap WaterTilemap;
        public Tile WaterTile; 
        public WaterGenerating WaterGenerator => waterGenerator; 

        public WaterManager(){ 
            waterDictionary = new Dictionary<Vector3Int, WaterCell>();
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        }

        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
<<<<<<< HEAD
            _waterGenerator.Enable(); 
            Debug.Log("Water flow success!");
        }
    
        public void SetWaterTile(Vector3Int position){
            _waterDictionary[position] = new WaterCell(); 
            TileManager.AddWaterTile(position);
        }

        
=======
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


>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
    }
}