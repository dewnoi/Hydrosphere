using System.Collections;
using System.Collections.Generic;
using UnityEngine;
<<<<<<< HEAD
using Hydrosphere.Tilemaps;
<<<<<<< HEAD
using Hydrosphere.Utility; 
=======
=======
using UnityEngine.Tilemaps;
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
>>>>>>> 05c7ca9 (Refactor: Fix water class name and correcting Structure)

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
<<<<<<< HEAD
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

        // Water flows
        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){ 
<<<<<<< HEAD
            _waterGenerator.EnableWaterGenerating(); 
=======
<<<<<<< HEAD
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

            ReconcileInflows(touched); 
            foreach (var cell in touched)
                cell.ApplyFlow(_waterDictionary);

            var stillWet = new List<Vector3Int>();
            foreach (var cell in touched){
                bool isChanges = cell.CommitFlow();

                if (cell.IsEmpty()){
                    _waterDictionary.Remove(cell.GetPosition());
                    TileManager.RemoveWaterTile(cell.GetPosition());
                } 
                else if (isChanges) {
                    TileManager.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
                    stillWet.Add(cell.GetPosition());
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
                        float outflowAmount = neighbor.GetOutflowTo(towardUs);
                        if (outflowAmount > 0f)
                        {
                            incomingTotal += outflowAmount;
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

        public bool GetWaterAmount(Vector3Int position, out float amount){ 
            _waterDictionary.TryGetValue(position, out WaterCell cell);
            
            if(cell != null) {
                amount = cell.GetWaterAmount(); 
                return true;  
            }

            amount = 0f; 
            return false;    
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