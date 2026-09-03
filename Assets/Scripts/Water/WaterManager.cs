using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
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
        }

        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
            _waterGenerator.Enable(); 
            Debug.Log("Water flow success!");
        }
    
        public void SetWaterTile(Vector3Int position){
            _waterDictionary[position] = new WaterCell(); 
            TileManager.AddWaterTile(position);
        }

        
    }
}