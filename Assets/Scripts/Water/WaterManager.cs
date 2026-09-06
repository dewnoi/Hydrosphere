using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WaterGenerating _waterGenerator; 
        private Dictionary<Vector3Int, WaterCell> _waterDictionary;
    
        public WaterGenerating WaterGenerator => _waterGenerator; 
        public TileManager TileManager; 
        public bool IsWaterFlow = false;

        // Allow other object access the water simulation.
        public static WaterManager Instance { get; private set; }

        private void Awake(){
            Instance = this;
            InitiateWaterManager();
            TriggerWaterFlow();
        }

        private void OnDestroy(){
            if (Instance == this) Instance = null;
        }

        public void InitiateWaterManager(){ 
            _waterDictionary = new Dictionary<Vector3Int, WaterCell>();

            // Create and store all existed water tile
            HashSet<Vector3Int> allWaterCells = TileManager.GetAllWaterCells(); 
            foreach (Vector3Int cell in allWaterCells) {
                _waterDictionary[cell] = new WaterCell(cell); 
            }
        }

        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
            _waterGenerator.Enable(); 
            Debug.Log("Water flow success!");
        }
        
        public List<Vector3Int> UpdateWaterTiles(IEnumerable<Vector3Int> positions){
            var touched = new List<WaterCell>();

            foreach (var pos in positions){
                if (!_waterDictionary.TryGetValue(pos, out WaterCell cell)){
                    cell = new WaterCell(pos, 0f);
                    _waterDictionary[pos] = cell;
                }
                touched.Add(cell);
            }

            foreach (var cell in touched)
                cell.CalculateFlow(_waterDictionary);

            foreach (var cell in touched)
                cell.ApplyFlow(_waterDictionary);

            var stillWet = new List<Vector3Int>();
            foreach (var cell in touched){
                cell.CommitFlow();

                if (cell.IsEmpty()){
                    _waterDictionary.Remove(cell.GetPosition());
                    TileManager.RemoveWaterTile(cell.GetPosition());
                } else {
                    TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
                    stillWet.Add(cell.GetPosition());
                }
            }

            return stillWet;
        }

        public void SetWaterLimiter(Vector3Int position, float waterFlowRatio, Vector3Int outflowDirection){
            if (!_waterDictionary.TryGetValue(position, out WaterCell currentCell))
                return ;

            currentCell.SetLimitWaterFlow(waterFlowRatio, outflowDirection);    
        }

        public void SetWaterLimiter(Vector3Int position){
            if (!_waterDictionary.TryGetValue(position, out WaterCell currentCell))
                return ;

            currentCell.RemoveLimitWaterFlow();    
        }

        public WaterCell GetWaterCell(Vector3Int position){ 
            _waterDictionary.TryGetValue(position, out WaterCell cell);
            return cell;        
        }

        public float GetWaterAmount(Vector3Int position){ 
            _waterDictionary.TryGetValue(position, out WaterCell cell);
            
            if(cell != null) 
                return cell.GetWaterAmount();  

            return -1f;    
        }

        
    }
}