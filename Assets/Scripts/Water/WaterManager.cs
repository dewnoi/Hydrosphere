using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Rendering;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Water
{
    // Owns the water simulation. The water itself (amount, quality) lives in GridManager's cells;
    // this class moves it around, redraws it, and keeps a list of which cells are wet.
    // Other systems should change water only through the methods here, so that list stays right.
    public class WaterManager: MonoBehaviour {
        [SerializeField] private WorldTileRenderer _worldTileRenderer;
        [SerializeField] private WaterGenerating _waterGenerator;

        private const float k_MaxInflowPerTick = 1f;

        public const float TileFootprintAreaSquareMeters = 3f * 3f;
        public const float TileMaxDepthMeters = 3f;
        public const float TileVolumeCubicMeters = TileFootprintAreaSquareMeters * TileMaxDepthMeters;

        public WaterGenerating WaterGenerator => _waterGenerator;
        private static TileManager TileManager => TileManager.Instance;
        public bool IsWaterFlow = false;

        // Positions of every cell with water, so AllWaterCells doesn't have to walk the whole grid.
        // Built from the grid the first time it is needed, then kept up to date by UpdateCellWater.
        private readonly HashSet<Vector3Int> _waterPositions = new HashSet<Vector3Int>();
        private bool _hasWaterIndex = false;

        // WaterGates, by the cell they sit on. Kept here, not in the cell, since only a few cells have one.
        private readonly Dictionary<Vector3Int, WaterLimiter> _limiters = new Dictionary<Vector3Int, WaterLimiter>();

        // Reused every tick so the flow doesn't allocate new lists each time.
        private readonly Dictionary<Vector3Int, GridCell> _batchCells = new Dictionary<Vector3Int, GridCell>();
        private readonly List<Outflow> _outflows = new List<Outflow>();
        private readonly Dictionary<Vector3Int, float> _incoming = new Dictionary<Vector3Int, float>();
        private readonly Dictionary<Vector3Int, float> _delta = new Dictionary<Vector3Int, float>();
        private readonly Dictionary<Vector3Int, float> _gained = new Dictionary<Vector3Int, float>();         // Water each cell takes in this tick
        private readonly Dictionary<Vector3Int, float> _gainedQuality = new Dictionary<Vector3Int, float>();  // Sum of amount * quality of that water

        // Allow other object access the water simulation.
        public static WaterManager Instance { get; private set; }

        private void Awake(){
            Instance = this;
        }

        // In Start, not Awake, so WaterGenerating, GridManager and the other systems are set up first.
        private void Start(){
            TriggerWaterFlow();
            SubscribeToGrid();
        }

        // This class wakes the water itself whenever ground, structures or water change,
        // so other classes never have to remember to trigger the flow.
        // Ground and structure changes come from GridManager.CellsChanged, which fires after GridManager
        // has updated its cells, so this never depends on which listener runs first.
        private void OnEnable(){
            SubscribeToGrid();
        }

        private void OnDisable(){
            if (GridManager != null) GridManager.CellsChanged -= HandleColumnChanged;
        }

        // GridManager may not be awake yet in OnEnable, so Start tries again. Removing first avoids subscribing twice.
        private void SubscribeToGrid(){
            if (GridManager == null) return;

            GridManager.CellsChanged -= HandleColumnChanged;
            GridManager.CellsChanged += HandleColumnChanged;
        }

        // Ground or a structure changed in this column: wake the water in it and next to it at every level,
        // since a hole may have opened or a wall gone. Water elsewhere keeps flowing as it was.
        private void HandleColumnChanged(Vector2Int column){
            for (int z = TileManager.GroundElevation; z <= TileManager.MaxElevation; z++)
                WakeWaterAround(new Vector3Int(column.x, column.y, z));
        }

        private void OnDestroy(){
            if (Instance == this) Instance = null;
        }

        private static GridManager GridManager => GridManager.Instance;

        // The cell at position if it has water, or null if it is dry ground, empty, or missing.
        public GridCell GetWaterCell(Vector3Int position)
        {
            if (GridManager.TryGetCell(position, out GridCell cell) && cell.HasWater)
                return cell;

            return null;
        }

        // The water list starts from whatever the grid loaded from the scene.
        private void EnsureWaterIndex()
        {
            if (_hasWaterIndex || GridManager == null) return;

            foreach (GridCell cell in GridManager.GetAllCells())
                if (cell.HasWater)
                    _waterPositions.Add(cell.Position);

            _hasWaterIndex = true;
        }

        // Call after changing the water in a cell: updates the water list and the tile,
        // and drops the cell once it holds neither ground nor water.
        private void UpdateCellWater(GridCell cell)
        {
            EnsureWaterIndex();
            Vector3Int position = cell.Position;

            if (cell.HasWater)
            {
                _waterPositions.Add(position);
                _worldTileRenderer.UpdateWaterTile(position, cell.WaterAmount);
            }
            else
            {
                _waterPositions.Remove(position);
                _worldTileRenderer.RemoveWaterTile(position);
                GridManager.RemoveCellIfEmpty(position);
            }
        }

        // Water flows
        [ContextMenu("Trigger Water Flow")]
        public void TriggerWaterFlow(){
            _waterGenerator.EnableWaterGenerate();
        }

        // Puts the water at position and its neighbors back in the flow queue, so they react to a change there.
        private void WakeWaterAround(Vector3Int position) => _waterGenerator.RequeueCell(position);

        // Runs one flow step for the batch of positions WaterGenerating picked.
        // Every cell first works out where its water goes, then all moves are applied at once,
        // so the order of the batch doesn't matter. Returns the cells that still hold water and changed.
        public List<Vector3Int> UpdateWaterTiles(IEnumerable<Vector3Int> positions){
            EnsureWaterIndex();
            _batchCells.Clear();
            _outflows.Clear();
            _incoming.Clear();
            _delta.Clear();
            _gained.Clear();
            _gainedQuality.Clear();

            // Cells in the batch take part even when dry, so water can flow into them.
            foreach (Vector3Int pos in positions)
            {
                GridCell cell = GridManager.EnsureCell(pos);
                if (cell.CanHoldWater)
                    _batchCells[pos] = cell;
            }

            // 1. Where each cell's water wants to go.
            foreach (GridCell cell in _batchCells.Values)
            {
                WaterLimiter? limiter = _limiters.TryGetValue(cell.Position, out WaterLimiter found) ? found : (WaterLimiter?)null;
                WaterFlow.CalculateOutflows(cell, GetFlowCell, limiter, _outflows);
            }

            // A WaterGate is one-way: water on its outflow side can't push back into it.
            for (int i = _outflows.Count - 1; i >= 0; i--)
            {
                Outflow outflow = _outflows[i];
                if (_limiters.TryGetValue(outflow.Target, out WaterLimiter gate)
                    && outflow.Source == outflow.Target + gate.OutflowDirection)
                    _outflows.RemoveAt(i);
            }

            // 2. A cell can't take in more than k_MaxInflowPerTick in one step; scale down everyone sending to it.
            foreach (Outflow outflow in _outflows)
                _incoming[outflow.Target] = (_incoming.TryGetValue(outflow.Target, out float sum) ? sum : 0f) + outflow.Amount;

            // 3. Add up what each cell loses and gains.
            foreach (Outflow outflow in _outflows)
            {
                float total = _incoming[outflow.Target];
                float amount = total > k_MaxInflowPerTick ? outflow.Amount * (k_MaxInflowPerTick / total) : outflow.Amount;

                AddDelta(outflow.Source, -amount);
                AddDelta(outflow.Target, amount);

                // Remember what flows in and how clean it is, to mix the quality below
                float sourceQuality = _batchCells[outflow.Source].WaterQuality;
                AddTo(_gained, outflow.Target, amount);
                AddTo(_gainedQuality, outflow.Target, amount * sourceQuality);
            }

            // 4. Apply. Cells that only receive water (like the bottom of a waterfall) can be outside the batch.
            foreach (Vector3Int pos in _batchCells.Keys)
                if (!_delta.ContainsKey(pos))
                    _delta[pos] = 0f;

            var stillWet = new List<Vector3Int>();
            foreach (KeyValuePair<Vector3Int, float> entry in _delta)
            {
                GridCell cell = GridManager.EnsureCell(entry.Key);
                float previousAmount = cell.WaterAmount;
                float mixedQuality = MixQuality(cell, entry.Key, previousAmount + entry.Value);
                cell.SetWaterAmount(previousAmount + entry.Value);
                cell.SetWaterQuality(mixedQuality);

                bool isChanged = !Mathf.Approximately(previousAmount, cell.WaterAmount);
                if (!cell.HasWater)
                {
                    UpdateCellWater(cell); // Dry now: clears the tile and drops the cell if it's empty
                }
                else if (isChanged)
                {
                    UpdateCellWater(cell);
                    stillWet.Add(entry.Key);
                }
            }

            return stillWet;
        }

        private void AddDelta(Vector3Int position, float amount) => AddTo(_delta, position, amount);

        private static void AddTo(Dictionary<Vector3Int, float> map, Vector3Int position, float amount)
            => map[position] = (map.TryGetValue(position, out float current) ? current : 0f) + amount;

        // Quality after this tick: the cell's own water that stayed, mixed with what flowed in, by amount.
        // Water that flows out leaves with the cell's quality, so it doesn't change what stays.
        private float MixQuality(GridCell cell, Vector3Int position, float newAmount)
        {
            if (!_gained.TryGetValue(position, out float gained) || gained <= 0f)
                return cell.WaterQuality;

            float kept = Mathf.Max(0f, newAmount - gained);
            float total = kept + gained;
            if (total <= 0f)
                return cell.WaterQuality;

            return (kept * cell.WaterQuality + _gainedQuality[position]) / total;
        }

        // Water can flow between two cells this tick if the other one has water or is in the batch.
        private GridCell GetFlowCell(Vector3Int position)
        {
            if (_batchCells.TryGetValue(position, out GridCell cell))
                return cell;

            return GetWaterCell(position);
        }

        // Outside usage
        // A WaterGate makes water at position flow only in outflowDirection, at waterFlowRatio of the normal rate.
        public void SetWaterLimiter(Vector3Int position, float waterFlowRatio, Vector3Int outflowDirection){
            _limiters[position] = new WaterLimiter(waterFlowRatio, outflowDirection);
            WakeWaterAround(position);
        }

        // Removes the WaterGate limit at position.
        public void SetWaterLimiter(Vector3Int position){
            _limiters.Remove(position);
            WakeWaterAround(position);
        }

        // Every cell that holds water, for systems like WeatherManager.
        // Walks a copy of the list, so callers can add or remove water while looping.
        public IEnumerable<GridCell> AllWaterCells
        {
            get
            {
                EnsureWaterIndex();

                foreach (Vector3Int position in new List<Vector3Int>(_waterPositions))
                {
                    GridCell cell = GetWaterCell(position);
                    if (cell != null)
                        yield return cell;
                }
            }
        }

        // Water cells on the edge of a body of water: at least one horizontal neighbor has no water.
        // The flow starts from these, since water in the middle has nowhere new to go.
        public HashSet<Vector3Int> GetWaterBoundCells()
        {
            var boundary = new HashSet<Vector3Int>();

            foreach (GridCell water in AllWaterCells)
            {
                Vector3Int position = water.Position;

                foreach (Vector3Int direction in TileDirection.HorizontalDirections)
                {
                    if (GetWaterCell(position + direction) == null)
                    {
                        boundary.Add(position);
                        break; // One dry neighbor is enough
                    }
                }
            }

            return boundary;
        }

        // Removes water from a cell directly. Returns how much was removed.
        public float ConsumeWater(Vector3Int position, float amountLost)
        {
            GridCell cell = GetWaterCell(position);
            if (cell == null) return 0f;

            float removed = cell.RemoveWater(amountLost);
            if (removed <= 0f)
                return 0f;

            UpdateCellWater(cell);
            WakeWaterAround(position); // So water next to it flows in to fill the gap
            return removed;
        }

        // Adds water to a cell that already has water. Returns how much was added.
        public float SupplyWater(Vector3Int position, float amountGained)
        {
            GridCell cell = GetWaterCell(position);
            if (cell == null)
                return 0f;

            float accepted = cell.AddWater(amountGained);

            if (accepted > 0f)
            {
                UpdateCellWater(cell);
                WakeWaterAround(position);
            }

            return accepted;
        }

        // Alt method, since SupplyWater WILL NOT create new water cells.
        // This one can fill a dry cell (not ground) and blends in the water quality.
        public float ReturnWater(Vector3Int position, float amountGained, float quality = 1f)
        {
            if (!CanTakeWater(position))
                return 0f;

            GridCell cell = GridManager.EnsureCell(position);
            if (!cell.CanHoldWater)
                return 0f;

            float accepted = cell.AddWater(amountGained, quality);

            if (accepted > 0f)
            {
                UpdateCellWater(cell);
                WakeWaterAround(position);
            }
            else
            {
                GridManager.RemoveCellIfEmpty(position);
            }

            return accepted;
        }

        // Water can be put here: inside the map. Ground is checked separately.
        public bool CanTakeWater(Vector3Int position)
            => GridManager.IsInsideMap(new Vector2Int(position.x, position.y));

        public bool GetWaterAmount(Vector3Int position, out float amount)
        {
            GridCell cell = GetWaterCell(position);
            if (cell != null)
            {
                amount = cell.WaterAmount;
                return true;
            }

            amount = 0f; // Default value when not found
            return false;
        }
    }
}
