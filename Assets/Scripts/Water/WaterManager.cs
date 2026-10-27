using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Rendering;

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WorldTileRenderer _worldTileRenderer;
        [SerializeField] private WaterGenerating _waterGenerator; 
        private Dictionary<Vector3Int, WaterCell> _waterDictionary;
        
        private const float k_MaxInflowPerTick = 1f;

        public const float TileFootprintAreaSquareMeters = 3f * 3f;
        public const float TileMaxDepthMeters = 3f;
        
        public WaterGenerating WaterGenerator => _waterGenerator; 
        public TileManager TileManager; 
        public bool IsWaterFlow = false;

        // Allow other object access the water simulation.
        public static WaterManager Instance { get; private set; }

        private void Awake(){
            Instance = this;
            InitiateWaterManager();
        }

        // In Start, not Awake, so WaterGenerating and the other systems are set up first.
        private void Start(){
            TriggerWaterFlow();
        }

        // Terrain changes can open new paths for water, so restart the flow whenever a column changes.
        private void OnEnable(){
            if (TileManager != null) TileManager.ColumnChanged += HandleColumnChanged;
        }

        private void OnDisable(){
            if (TileManager != null) TileManager.ColumnChanged -= HandleColumnChanged;
        }

        private void HandleColumnChanged(Vector2Int column) => TriggerWaterFlow();

        private void OnDestroy(){
            if (Instance == this) Instance = null;
        }

        public void InitiateWaterManager(){ 
            _waterDictionary = new Dictionary<Vector3Int, WaterCell>();

            // Create and store all existed water tile
            HashSet<Vector3Int> allWaterCells = _worldTileRenderer.GetAllWaterCells(); 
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

        // Target only specific cell while other is continue doing its thing.
        public void TriggerWaterFlow(Vector3Int position) => _waterGenerator.RequeueCell(position);
        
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
                    _worldTileRenderer.RemoveWaterTile(cell.GetPosition());
                } 
                else if (isChanges) {
                    _worldTileRenderer.UpdateWaterTile(cell.GetPosition(), cell.GetWaterAmount());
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

        // For all systems that require data of every existing water cell such as WeatherManager,
        public IEnumerable<WaterCell> AllWaterCells => _waterDictionary.Values;

        // Remove wateramount from watercell directly.
        public float ConsumeWater(Vector3Int position, float amountLost)
        {
            if (!_waterDictionary.TryGetValue(position, out WaterCell cell)) return 0f;

            float removed = cell.ReduceWaterAmount(amountLost);
            if (removed <= 0f) 
                return 0f;

            if (cell.IsEmpty())
            {
                _waterDictionary.Remove(position);
                _worldTileRenderer.RemoveWaterTile(position);
            }
            else
            {
                _worldTileRenderer.UpdateWaterTile(position, cell.GetWaterAmount());
            }

            return removed;
        }

        // Add wateramount from watercell directly.
        public float SupplyWater(Vector3Int position, float amountGained)
        {
            if (!_waterDictionary.TryGetValue(position, out WaterCell cell))
                return 0f;

            float accepted = cell.AddWaterAmount(amountGained);

            if (accepted > 0f)
            {
                _worldTileRenderer.UpdateWaterTile(position, cell.GetWaterAmount());
                TriggerWaterFlow(position);
            }

            return accepted;
        }

        // Alt method, since SupplyWater WILL NOT create new water cells.
        // and this method will add water quality to it.
        public float ReturnWater(Vector3Int position, float amountGained, float quality = 1f)
        {
            if (!_waterDictionary.TryGetValue(position, out WaterCell cell))
            {
                cell = new WaterCell(position, 0f);
                _waterDictionary[position] = cell;
            }

            float accepted = cell.AddWaterAmount(amountGained, quality);

            if (accepted > 0f)
            {
                _worldTileRenderer.UpdateWaterTile(position, cell.GetWaterAmount());
                TriggerWaterFlow(position);
                
            }

            return accepted;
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
    }
}