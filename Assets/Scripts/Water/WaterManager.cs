using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Rendering;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Water
{
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WorldTileRenderer _worldTileRenderer;
        [SerializeField] private WaterGenerating _waterGenerator; 
        
        private const float k_MaxInflowPerTick = 1f;

        public const float TileFootprintAreaSquareMeters = 3f * 3f;
        public const float TileMaxDepthMeters = 3f;
        
        public WaterGenerating WaterGenerator => _waterGenerator;
        private static TileManager TileManager => TileManager.Instance;
        public bool IsWaterFlow = false;

        // Allow other object access the water simulation.
        public static WaterManager Instance { get; private set; }

        private void Awake(){
            Instance = this;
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

        // Water now lives in GridManager's cells; these three helpers are the only way this class touches it.
        private static GridManager GridManager => GridManager.Instance;

        // The water at position, or null if the cell is dry ground, empty, or missing.
        public WaterCell GetWaterCell(Vector3Int position)
        {
            if (GridManager.TryGetCell(position, out GridCell cell))
                return cell.Water;

            return null;
        }

        // Write path only: makes sure position has water to write into, adding an empty (0 amount) one if needed.
        // Reads use GetWaterCell, which never adds cells.
        private WaterCell EnsureWaterCell(Vector3Int position)
        {
            GridCell cell = GridManager.EnsureCell(position);
            if (!cell.HasWater)
            {
                cell.SetWater(new WaterCell(position, 0));
            }
            return cell.Water;
        }

        // Removes the water at position and drops the cell if nothing is left in it.
        private void RemoveWaterCell(Vector3Int position)
        {
            if (GridManager.TryGetCell(position, out GridCell cell))
            {
                cell.ClearWater();
                GridManager.RemoveCellIfEmpty(position);
            }
            _worldTileRenderer.RemoveWaterTile(position);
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
                WaterCell cell = EnsureWaterCell(pos);
                touched.Add(cell);
            }

            foreach (var cell in touched)
                cell.CalculateFlow(GridManager.Cells);

            ReconcileInflows(touched); 
            foreach (var cell in touched)
                cell.ApplyFlow(GridManager.Cells);

            var stillWet = new List<Vector3Int>();
            foreach (var cell in touched){
                bool isChanges = cell.CommitFlow();

                if (cell.IsEmpty()){
                    RemoveWaterCell(cell.GetPosition());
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
                    WaterCell neighbor = GetWaterCell(pos + dir);
                    if (neighbor != null)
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
                WaterCell above = GetWaterCell(pos + upDir);
                if (above != null)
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
            WaterCell currentCell = GetWaterCell(position);
            if (currentCell == null)
                return ;

            currentCell.SetLimitWaterFlow(waterFlowRatio, outflowDirection);    
        }

        public void SetWaterLimiter(Vector3Int position){
            WaterCell currentCell = GetWaterCell(position);
            if (currentCell == null)
                return ;

            currentCell.RemoveLimitWaterFlow();    
        }

        // For all systems that require data of every existing water cell such as WeatherManager.
        // Walks every grid cell and hands out the ones holding water, one at a time.
        public IEnumerable<WaterCell> AllWaterCells
        {
            get
            {
                foreach (GridCell cell in GridManager.GetAllCells())
                    if (cell.HasWater)
                        yield return cell.Water;
            }
        }

        // Water cells on the edge of a body of water: at least one horizontal neighbor has no water.
        // The flow starts from these, since water in the middle has nowhere new to go.
        public HashSet<Vector3Int> GetWaterBoundCells()
        {
            var boundary = new HashSet<Vector3Int>();

            foreach (WaterCell water in AllWaterCells)
            {
                Vector3Int position = water.GetPosition();   // where this water is

                foreach (Vector3Int direction in TileDirection.HorizontalDirections)
                {
                    if (GetWaterCell(position + direction) == null)                 // the neighbor has no water
                    {
                        boundary.Add(position);
                        break;                // one dry neighbor is enough, stop checking
                    }
                }
            }

            return boundary;
        }

        // Remove wateramount from watercell directly.
        public float ConsumeWater(Vector3Int position, float amountLost)
        {
            WaterCell cell = GetWaterCell(position);
            if (cell == null) return 0f;

            float removed = cell.ReduceWaterAmount(amountLost);
            if (removed <= 0f) 
                return 0f;

            if (cell.IsEmpty())
            {
                RemoveWaterCell(position);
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
            WaterCell cell = GetWaterCell(position);
            if (cell == null)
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
            WaterCell cell = EnsureWaterCell(position);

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
            WaterCell cell = GetWaterCell(position);
            if (cell != null)
            {
                amount = cell.GetWaterAmount();
                return true;
            }

            amount = 0f; // Default value when not found
            return false;
        }
    }
}