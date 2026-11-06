using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Calendar;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Infiltration
{
    public class InfiltrationManager : MonoBehaviour
    {
        public static InfiltrationManager Instance { get; private set; }

        // Debug purpose only
        public TileProperties Properties => _tileProperties;
        public float LastAbsorbed { get; private set; } // Water to tiles
        public float LastMovedDown { get; private set; } // Tiels to tiles
        public float LastMovedSideways { get; private set; } // Tiels to tiles
        public float LastReturned { get; private set; } // Tiles back to water cells (gaining)
        public float LastSeeped { get; private set; } // Tiles out of full blocks into a pit as new water (seepage)

        [SerializeField] private TileProperties _tileProperties;

        [Header("Speed")]
        [Tooltip("Raise it to make everything soak faster, lower it to slow it down.")]
        [Min(0f)] [SerializeField] private float _rateMultiplier = 1f;

        [Header("Seepage into pits")]
        [Tooltip("How full the drainable part of a block must be to count as full. A one-block pit with 4 full sides and a full floor seeps, and only the part above this level leaves.")]
        [Range(0.5f, 1f)] [SerializeField] private float _seepageThreshold = 0.9f;

        [Tooltip("Smallest amount (tiles) that is let out at once, so no tiny puddles are made.")]
        [Min(0f)] [SerializeField] private float _minSeepageBatch = 0.01f;

        [Header("Debug fill")]
        [Tooltip("Moisture that 'Fill All Blocks Moisture' fills every block up to.")]
        [Min(0f)] [SerializeField] private float _fillMoistureAmount = 1f;

        private const float k_TileVolumeCubicMeters = WaterManager.TileFootprintAreaSquareMeters * WaterManager.TileMaxDepthMeters;

        private struct Flow
        {
            public GridCell From;
            public GridCell To;
            public float Amount;
            public float Quality;
            public float Available;
            public float Room;
            public bool IsDown;
        }

        private readonly List<Vector3Int> _waterBuffer = new List<Vector3Int>(); // ConsumeWater edits the water dictionary while we loop over it

        private readonly List<Flow> _flows = new List<Flow>();
        private readonly List<GridCell> _seepBuffer = new List<GridCell>();   // SeepFromFaces adds cells while we loop
        private readonly HashSet<Vector3Int> _seepPits = new HashSet<Vector3Int>();
        private readonly List<GridCell> _pitSides = new List<GridCell>();
        private readonly List<float> _pitAmounts = new List<float>();
        private float _returnedThisHour;   // soil to water
        private readonly Dictionary<GridCell, float> _outTotal = new Dictionary<GridCell, float>();
        private readonly Dictionary<GridCell, float> _inTotal = new Dictionary<GridCell, float>();
        private bool _subscribed;
        private GridManager _subscribedGrid;

        // Moisture that left the ground when a block was removed.
        public event System.Action<float> MoistureReleased;

        private bool IsReady =>
            _tileProperties != null
            && WaterManager.Instance != null
            && GridManager.Instance != null
            && GridManager.Instance.TileManager != null; // Change when tile manager instance is available


        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable() => TrySubscribe();

        private void OnDisable()
        {
            if (_subscribedGrid != null) _subscribedGrid.BlockRemoving -= ReleaseMoisture;
            _subscribedGrid = null;

            if (!_subscribed) return;
            if (TimeManager.Instance != null) TimeManager.Instance.OnHourChanged -= HandleHourChanged;
            _subscribed = false;
        }

        private void Start()
        {
            if (_tileProperties == null)
            {
                Debug.LogError("[InfiltrationManager] No TileProperties assigned, the infiltration system is off.", this);
                enabled = false;
                return;
            }

            TrySubscribe();
        }

        private void TrySubscribe()
        {
            if (_subscribedGrid == null && GridManager.Instance != null)
            {
                _subscribedGrid = GridManager.Instance;
                _subscribedGrid.BlockRemoving += ReleaseMoisture;
            }

            if (_subscribed || TimeManager.Instance == null) return;
            TimeManager.Instance.OnHourChanged += HandleHourChanged;
            _subscribed = true;
        }

        private void HandleHourChanged()
        {
            if (!IsReady) return;

            float absorbed = InfiltrateFromSurface();

            _flows.Clear();
            foreach (GridCell cell in GridManager.Instance.GetAllCells())
            {
                if (cell.Moisture <= 0f || !cell.HasTerrain || !_tileProperties.TryGetEntry(cell.Terrain, out TileEntry entry)) continue;
                PlanDown(cell, entry, _flows);
                PlanSideways(cell, entry, _flows);
            }
            ApplyFlows(_flows, out float movedDown, out float movedSideways);

            // Moisture back to water tiles
            float seeped = SeepFromFaces();

            // Debug purpose only
            LastAbsorbed = absorbed;
            LastMovedDown = movedDown;
            LastMovedSideways = movedSideways;
            LastReturned = _returnedThisHour;
            LastSeeped = seeped;
        }

        // Play mode only: right click this component's header (or the three dots) > "Run Infiltration Now"
        // to run one hour of infiltration at once, without waiting for the game hour to change.
        [ContextMenu("Run Infiltration Now")]
        private void RunInfiltrationNow()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[InfiltrationManager] Not ready, press Play first and check TileProperties is assigned.", this);
                return;
            }
            HandleHourChanged();
        }

        // Fill all block moisture for debug
        [ContextMenu("Fill All Blocks Moisture")]
        private void FillAllBlocksMoisture()
        {
            if (_tileProperties == null || GridManager.Instance == null)
            {
                Debug.LogWarning("[InfiltrationManager] Not ready, press Play first and check TileProperties is assigned.", this);
                return;
            }

            int filled = 0;
            float added = 0f;
            foreach (GridCell cell in GridManager.Instance.GetAllCells())
            {
                if (!cell.HasTerrain || cell.Moisture >= _fillMoistureAmount) continue;

                float amount = AddMoisture(cell, _fillMoistureAmount - cell.Moisture, 1f);
                if (amount <= 0f) continue;

                filled++;
                added += amount;
            }

            Debug.Log($"[InfiltrationManager] Filled {filled} blocks up to {_fillMoistureAmount:F3}, added {added:F3} tiles of water ({added * k_TileVolumeCubicMeters:F1} m3).", this);
        }

        // Total water held in all blocks (m3) for debug.
        public float CalculateTotalMoistureVolume()
        {
            if (GridManager.Instance == null) return 0f;

            float total = 0f;
            foreach (GridCell cell in GridManager.Instance.GetAllCells())
                total += cell.Moisture;
            return total * k_TileVolumeCubicMeters;
        }

        // Used this when not know that file not know capacity of tile and not want to reference to tile prpperties.
        public float AddMoisture(GridCell cell, float amount, float quality = 1f)
        {
            if (_tileProperties == null || !cell.HasTerrain) return 0f;
            if (!_tileProperties.TryGetEntry(cell.Terrain, out TileEntry entry)) return 0f;
            return cell.AddMoisture(amount, quality, entry.Capacity);
        }

        // GridManager raises BlockRemoving then moisture goes back to the air.
        private void ReleaseMoisture(GridCell cell)
        {
            float quality = cell.Quality;
            float moisture = cell.ReduceMoisture(cell.Moisture);
            if (moisture <= 0f) return;

            if (MoistureReleased != null)
            {
                MoistureReleased(moisture * k_TileVolumeCubicMeters);
                return;
            }
        }

        // Every water cell gives some of its water to the block under it and to the blocks beside it.
        private float InfiltrateFromSurface()
        {
            _waterBuffer.Clear();
            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                _waterBuffer.Add(cell.GetPosition());

            _returnedThisHour = 0f;
            float total = 0f;
            foreach (Vector3Int waterPos in _waterBuffer)
            {
                total += TryAbsorb(waterPos, waterPos + TileDirection.DownDirection);
                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                    total += ExchangeThroughSide(waterPos, waterPos + dir);
            }
            return total;
        }

        // Water into the block under it.
        private float TryAbsorb(Vector3Int waterPos, Vector3Int tilePos)
        {
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(waterPos);
            if (waterCell == null) return 0f;
            float available = waterCell.GetWaterAmount();
            if (available <= 0f) return 0f;

            if (!GridManager.Instance.TryGetCell(tilePos, out GridCell tileCell) || !tileCell.HasTerrain) return 0f;
            if (!_tileProperties.TryGetEntry(tileCell.Terrain, out TileEntry entry)) return 0f;

            float rate = TileProperties.InfiltrationTilesPerHour(entry, tileCell.Moisture) * _rateMultiplier;
            float wanted = Mathf.Min(available, Mathf.Min(rate, entry.Capacity - tileCell.Moisture));
            if (wanted <= 0f) return 0f;

            float quality = waterCell.GetQuality();

            // What ConsumeWater really removed is what the block receives.
            float removed = WaterManager.Instance.ConsumeWater(waterPos, wanted);
            if (removed <= 0f) return 0f;

            AddMoisture(tileCell, removed, quality);
            return removed;
        }

        // Side of a water cell against the block beside it. Same level only exchange between water and tiles.
        private float ExchangeThroughSide(Vector3Int waterPos, Vector3Int tilePos)
        {
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(waterPos);
            if (waterCell == null) return 0f;
            if (!GridManager.Instance.TryGetCell(tilePos, out GridCell tileCell) || !tileCell.HasTerrain) return 0f;
            if (!_tileProperties.TryGetEntry(tileCell.Terrain, out TileEntry entry)) return 0f;

            float drainableSpace = entry.Capacity - entry.SpecificRetention;   // Sy
            if (drainableSpace <= 0f) return 0f;

            float water = waterCell.GetWaterAmount();
            float waterLevel = Mathf.Min(water, 1f);
            float drainable = Mathf.Max(0f, tileCell.Moisture - entry.SpecificRetention);
            float soilLevel = Mathf.Clamp01(drainable / drainableSpace);
            float difference = waterLevel - soilLevel;

            if (difference > 0f)
            {
                // Losing
                float fillToRetention = Mathf.Max(0f, entry.SpecificRetention - tileCell.Moisture);
                float toEqualLevel = (drainableSpace * waterLevel - drainable) / (1f + drainableSpace);
                float rate = TileProperties.InfiltrationTilesPerHour(entry, tileCell.Moisture) * waterLevel * _rateMultiplier;
                float room = entry.Capacity - tileCell.Moisture;
                float wanted = Mathf.Min(Mathf.Min(water, rate), Mathf.Min(room, fillToRetention + toEqualLevel));
                if (wanted <= 0f) return 0f;

                float quality = waterCell.GetQuality();   // read first, the water cell is deleted when it runs dry
                float removed = WaterManager.Instance.ConsumeWater(waterPos, wanted);
                if (removed <= 0f) return 0f;

                float added = AddMoisture(tileCell, removed, quality);
                if (added < removed) WaterManager.Instance.ReturnWater(waterPos, removed - added, quality);
                return added;
            }

            if (difference < 0f)
            {
                // Gaining
                float toEqualLevel = (drainable - drainableSpace * waterLevel) / (1f + drainableSpace);
                float rate = TileProperties.LateralTilesPerHour(entry) * _rateMultiplier * -difference;
                float wanted = Mathf.Min(Mathf.Min(rate, toEqualLevel), Mathf.Min(drainable, 1f - water));
                if (wanted <= 0f) return 0f;

                float quality = tileCell.Quality;
                float taken = tileCell.ReduceMoisture(wanted);
                if (taken <= 0f) return 0f;

                float accepted = WaterManager.Instance.ReturnWater(waterPos, taken, quality);
                if (accepted < taken) AddMoisture(tileCell, taken - accepted, quality);
                _returnedThisHour += accepted;
            }
            return 0f;
        }

        // Seepage into a pit (empty cell with floor tiles and 4 sides).
        private float SeepFromFaces()
        {
            GridManager grid = GridManager.Instance;
            _seepBuffer.Clear();
            _seepPits.Clear();
            foreach (GridCell cell in grid.GetAllCells())
                if (cell.HasTerrain && cell.Moisture > 0f) _seepBuffer.Add(cell);   // ReturnWater can add cells, so don't loop over them directly

            float total = 0f;
            foreach (GridCell cell in _seepBuffer)
            {
                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                {
                    var pitPos = new Vector3Int(cell.Position.x + dir.x, cell.Position.y + dir.y, cell.Position.z);
                    if (_seepPits.Add(pitPos)) total += SeepIntoPit(pitPos);   // each pit once, 4 blocks point at it
                }
            }
            return total;
        }

        private float SeepIntoPit(Vector3Int pitPos)
        {
            GridManager grid = GridManager.Instance;
            if (!grid.IsInsideMap(new Vector2Int(pitPos.x, pitPos.y))) return 0f;
            if (grid.TryGetCell(pitPos, out GridCell pit) && !pit.IsEmpty) return 0f;

            // The floor tile must be full..
            if (!grid.TryGetCell(pitPos + TileDirection.DownDirection, out GridCell floor) || !IsFull(floor)) return 0f;

            _pitSides.Clear();
            _pitAmounts.Clear();
            float planned = 0f;
            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                if (!grid.TryGetCell(new Vector3Int(pitPos.x + dir.x, pitPos.y + dir.y, pitPos.z), out GridCell side) || !IsFull(side)) return 0f;
                _tileProperties.TryGetEntry(side.Terrain, out TileEntry entry);

                float drainableSpace = entry.Capacity - entry.SpecificRetention;
                float drainable = side.Moisture - entry.SpecificRetention;
                float excess = drainable - _seepageThreshold * drainableSpace;
                float rate = TileProperties.LateralTilesPerHour(entry) * _rateMultiplier * (drainable / drainableSpace);

                float amount = Mathf.Max(0f, Mathf.Min(excess, rate));
                _pitSides.Add(side);
                _pitAmounts.Add(amount);
                planned += amount;
            }
            // Not seep if to small amount
            if (planned < _minSeepageBatch) return 0f;

            float total = 0f;
            for (int i = 0; i < _pitSides.Count; i++)
            {
                if (_pitAmounts[i] <= 0f) continue;

                GridCell side = _pitSides[i];
                float quality = side.Quality;
                float taken = side.ReduceMoisture(_pitAmounts[i]);
                if (taken <= 0f) continue;

                float accepted = WaterManager.Instance.ReturnWater(pitPos, taken, quality);
                if (accepted < taken) AddMoisture(side, taken - accepted, quality);
                total += accepted;
            }
            return total;
        }

        // Check water level which threshold.
        private bool IsFull(GridCell cell)
        {
            if (!cell.HasTerrain || !_tileProperties.TryGetEntry(cell.Terrain, out TileEntry entry)) return false;

            float drainableSpace = entry.Capacity - entry.SpecificRetention;
            if (drainableSpace <= 0f) return false;

            return (cell.Moisture - entry.SpecificRetention) / drainableSpace >= _seepageThreshold;
        }

        // Moisture go down
        private void PlanDown(GridCell cell, TileEntry entry, List<Flow> flows)
        {
            float excess = cell.Moisture - entry.SpecificRetention;
            if (excess <= 0f) return;

            Vector3Int belowPos = cell.Position + TileDirection.DownDirection;
            if (!GridManager.Instance.TryGetCell(belowPos, out GridCell below) || !below.HasTerrain) return;
            if (!_tileProperties.TryGetEntry(below.Terrain, out TileEntry belowEntry)) return;

            float rate = TileProperties.InfiltrationTilesPerHour(belowEntry, below.Moisture) * _rateMultiplier;
            AddFlow(flows, cell, below, belowEntry, Mathf.Min(excess, rate), true);
        }

        // Sideways
        private void PlanSideways(GridCell cell, TileEntry entry, List<Flow> flows)
        {
            if (entry.Porosity <= 0f) return;
            float wetness = cell.Moisture / entry.Porosity;

            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                var neighbourPos = new Vector3Int(cell.Position.x + dir.x, cell.Position.y + dir.y, cell.Position.z);
                if (!GridManager.Instance.TryGetCell(neighbourPos, out GridCell neighbour) || !neighbour.HasTerrain) continue;   // no block here, the water stays
                if (!_tileProperties.TryGetEntry(neighbour.Terrain, out TileEntry neighbourEntry) || neighbourEntry.Porosity <= 0f) continue;

                float difference = wetness - neighbour.Moisture / neighbourEntry.Porosity;
                if (difference <= 0f) continue;

                // The tighter of the two blocks sets the pace.
                float conductivity = Mathf.Min(TileProperties.LateralTilesPerHour(entry), TileProperties.LateralTilesPerHour(neighbourEntry));
                float amount = conductivity * _rateMultiplier * difference;

                amount = Mathf.Min(amount, difference * Mathf.Min(entry.Porosity, neighbourEntry.Porosity) * 0.25f);
                AddFlow(flows, cell, neighbour, neighbourEntry, amount, false);
            }
        }

        private static void AddFlow(List<Flow> flows, GridCell source, GridCell target, TileEntry targetEntry, float amount, bool isDown)
        {
            if (amount <= 0f) return;
            flows.Add(new Flow
            {
                From = source,
                To = target,
                Amount = amount,
                Quality = source.Quality,
                Available = source.Moisture,
                Room = targetEntry.Capacity - target.Moisture,
                IsDown = isDown
            });
        }

        private void ApplyFlows(List<Flow> flows, out float movedDown, out float movedSideways)
        {
            _outTotal.Clear();
            _inTotal.Clear();
            foreach (Flow flow in flows)
            {
                _outTotal.TryGetValue(flow.From, out float o);
                _outTotal[flow.From] = o + flow.Amount;
                _inTotal.TryGetValue(flow.To, out float i);
                _inTotal[flow.To] = i + flow.Amount;
            }

            movedDown = 0f;
            movedSideways = 0f;
            foreach (Flow flow in flows)
            {
                float scale = 1f;
                if (_outTotal[flow.From] > flow.Available) scale = Mathf.Min(scale, flow.Available / _outTotal[flow.From]);
                if (_inTotal[flow.To] > flow.Room) scale = Mathf.Min(scale, Mathf.Max(0f, flow.Room) / _inTotal[flow.To]);

                float amount = flow.Amount * scale;
                if (amount <= 0f) continue;

                // If the target can't hold all of it, the rest goes back to the source.
                float taken = flow.From.ReduceMoisture(amount);
                float added = AddMoisture(flow.To, taken, flow.Quality);
                AddMoisture(flow.From, taken - added, flow.Quality);
                if (flow.IsDown) movedDown += added; else movedSideways += added;
            }
        }
    }
}