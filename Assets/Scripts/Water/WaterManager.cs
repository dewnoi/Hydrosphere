using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
<<<<<<< HEAD
<<<<<<< HEAD
<<<<<<< HEAD
using Hydrosphere.Utility; 
=======
=======
using UnityEngine.Tilemaps;
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
>>>>>>> 05c7ca9 (Refactor: Fix water class name and correcting Structure)
=======
>>>>>>> d86f665 (feat: Grid trigger water flow)
=======
using Hydrosphere.Utility; 
>>>>>>> bc03aca (fix bug: Correct waterflow logic)

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WaterGenerating _waterGenerator; 
        private Dictionary<Vector3Int, WaterCell> _waterDictionary;
<<<<<<< HEAD
<<<<<<< HEAD
        
        private const float k_MaxInflowPerTick = 1f; 
        
=======
    
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
        
        private const float k_MaxInflowPerTick = 1f; 
        
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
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
<<<<<<< HEAD
<<<<<<< HEAD
            _waterGenerator.EnableWaterGenerating(); 
=======
<<<<<<< HEAD
=======
>>>>>>> d86f665 (feat: Grid trigger water flow)
            _waterGenerator.Enable(); 
>>>>>>> 05c7ca9 (Refactor: Fix water class name and correcting Structure)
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

<<<<<<< HEAD
<<<<<<< HEAD
            ReconcileInflows(touched); 
=======
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
            ReconcileInflows(touched); 
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
            foreach (var cell in touched)
                cell.ApplyFlow(_waterDictionary);

            var stillWet = new List<Vector3Int>();
            foreach (var cell in touched){
<<<<<<< HEAD
<<<<<<< HEAD
                bool isChanges = cell.CommitFlow();
=======
                cell.CommitFlow();
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
                bool isChanges = cell.CommitFlow();
>>>>>>> bc03aca (fix bug: Correct waterflow logic)

                if (cell.IsEmpty()){
                    _waterDictionary.Remove(cell.GetPosition());
                    TileManager.RemoveWaterTile(cell.GetPosition());
<<<<<<< HEAD
<<<<<<< HEAD
                } 
                else if (isChanges) {
=======
                } else {
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
                } 
                else if (isChanges) {
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
                    TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
                    stillWet.Add(cell.GetPosition());
                }
            }

            return stillWet;
        }

<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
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
<<<<<<< HEAD
                        float outflowAmount = neighbor.GetOutflowTo(towardUs);
                        if (outflowAmount > 0f)
                        {
                            incomingTotal += outflowAmount;
=======
                        float amt = neighbor.GetOutflowTo(towardUs);
                        if (amt > 0f)
                        {
                            incomingTotal += amt;
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
                            contributors.Add((neighbor, towardUs));
                        }
                    }
                }

                Vector3Int upDir = TileDirection.UpDirection;
                if (_waterDictionary.TryGetValue(pos + upDir, out WaterCell above))
                {
                    Vector3Int towardUs = -upDir;
                    float amt = above.GetOutflowTo(towardUs);
                    if (amt > 0f)
                    {
                        incomingTotal += amt;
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
<<<<<<< HEAD
=======
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
>>>>>>> bc03aca (fix bug: Correct waterflow logic)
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
<<<<<<< HEAD
        }

        public bool GetWaterAmount(Vector3Int position, out float amount){ 
            _waterDictionary.TryGetValue(position, out WaterCell cell);
            
            if(cell != null) {
                amount = cell.GetWaterAmount(); 
                return true;  
            }

            amount = 0f; 
            return false;    
=======
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        }

        public float GetWaterAmount(Vector3Int position){ 
            _waterDictionary.TryGetValue(position, out WaterCell cell);
            
            if(cell != null) 
                return cell.GetWaterAmount();  

            return -1f;    
        }

        
    }
}