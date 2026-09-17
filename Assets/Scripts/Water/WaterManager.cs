using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility; 

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WaterGenerating _waterGenerator; 
        private Dictionary<Vector3Int, WaterCell> _waterDictionary;
        
        private const float k_MaxInflowPerTick = 1f; 
        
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

        // Water flows
        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
            _waterGenerator.EnableWaterGenerate(); 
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

            ReconcileInflows(touched); 
            foreach (var cell in touched){
                cell.ApplyFlow(_waterDictionary);
            }

            var stillWet = new List<Vector3Int>();
            foreach (var cell in touched){
                bool isChanges = cell.CommitFlow();

                // Water can't flow anywhere else, make it overflow (generate new cells above the current tile)
                bool isOverflow = !cell.HasOutflow() && (cell.GetWaterAmount() > WaterCellConfig.WaterAmountPerBlock);

                if (cell.IsEmpty()){
                    _waterDictionary.Remove(cell.GetPosition());
                    TileManager.RemoveWaterTile(cell.GetPosition());
                } 
                else if (isChanges) {
                    TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
                    stillWet.Add(cell.GetPosition());
                }
                else if (!isChanges && isOverflow){ 
                    Vector3Int currentPosition = cell.GetPosition(); 

                    // Can't elevate any further. Might need to increase this.
                    if (currentPosition.z > TileManager.k_MaxElevation) 
                        continue;

                    Vector3Int abovePosition = currentPosition + new Vector3Int(0,0,1); 
                    float waterAmount = cell.GetWaterAmount(); 

                    cell.SetWaterAmount(WaterCellConfig.WaterAmountPerBlock);

                    _waterDictionary[abovePosition] = new WaterCell(abovePosition, waterAmount - WaterCellConfig.WaterAmountPerBlock);
                    stillWet.Add(abovePosition); 

                    TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
                    TileManager.UpdateWaterTile(abovePosition, waterAmount - WaterCellConfig.WaterAmountPerBlock);
                    
                }
            }

            return stillWet;
        }

        private void ReconcileInflows(List<WaterCell> touched)
        {
            foreach (var cell in touched)
            {
                Vector3Int pos = cell.GetPosition();
                float incomingTotal = 0f;
                var contributors = new List<(WaterCell neighbor, Vector3Int towardUs)>();

                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                {
                    if (_waterDictionary.TryGetValue(pos + dir, out WaterCell neighbor))
                    {
                        Vector3Int towardUs = -dir;
                        float waterAmount = neighbor.GetOutflowTo(towardUs);
                        if (waterAmount > 0f)
                        {
                            incomingTotal += waterAmount;
                            contributors.Add((neighbor, towardUs));
                        }
                    }
                }

                Vector3Int upDir = TileDirection.UpDirection;
                if (_waterDictionary.TryGetValue(pos + upDir, out WaterCell above))
                {
                    Vector3Int towardUs = -upDir;
                    float waterAmount = above.GetOutflowTo(towardUs);
                    if (waterAmount > 0f)
                    {
                        incomingTotal += waterAmount;
                        contributors.Add((above, towardUs));
                    }
                }

                if (incomingTotal > k_MaxInflowPerTick && incomingTotal > 0f)
                {
                    float scale = k_MaxInflowPerTick / incomingTotal;
                    foreach (var (neighbor, towardUs) in contributors)
                        neighbor.ScaleOutflowTo(towardUs, scale);
                }
            }
        }

        // Outside usage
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

        public bool GetWaterAmount(Vector3Int position, out float amount)
        { 
            if (_waterDictionary.TryGetValue(position, out WaterCell cell) && cell != null)
            {
                amount = cell.GetWaterAmount();
                return true;
            }

            amount = 0f; // Default value when not found
            return false;
        }

        public bool AddWaterAtPosition(Vector3Int position, float amount){ 
            if (!_waterDictionary.TryGetValue(position, out WaterCell cell))
                return false; 

            cell.AddWaterAmount(amount);
            TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());

            return true;
        }
        
    }
}