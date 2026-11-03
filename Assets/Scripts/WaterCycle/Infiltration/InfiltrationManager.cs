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

        [SerializeField] private TileProperties _tileProperties;

        [Header("Speed")]
        [Tooltip("Raise it to make everything soak faster, lower it to slow it down.")]
        [Min(0f)] [SerializeField] private float _rateMultiplier = 1f;

        private struct Flow
        {
            public GridCell From;
            public GridCell To;
            public float Amount;
            public float Available;
            public float Room;
            public bool IsDown;
        }

        private readonly List<Vector3Int> _waterBuffer = new List<Vector3Int>(); // ConsumeWater edits the water dictionary while we loop over it

        // Reused every hour (cleared, not recreated) so a tick makes no garbage.
        private readonly List<Flow> _flows = new List<Flow>();
        private readonly Dictionary<GridCell, float> _outTotal = new Dictionary<GridCell, float>();
        private readonly Dictionary<GridCell, float> _inTotal = new Dictionary<GridCell, float>();
        private bool _subscribed;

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
                if (cell.Moisture <= 0f || !_tileProperties.TryGetEntry(cell.Terrain, out TileEntry entry)) continue;
                PlanDown(cell, entry, _flows);
                PlanSideways(cell, entry, _flows);
            }
            ApplyFlows(_flows, out float movedDown, out float movedSideways);

            // Debug purpose only
            LastAbsorbed = absorbed;
            LastMovedDown = movedDown;
            LastMovedSideways = movedSideways;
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

        // Every water cell gives some of its water to the block under it and to the blocks beside it.
        private float InfiltrateFromSurface()
        {
            _waterBuffer.Clear();
            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                _waterBuffer.Add(cell.GetPosition());

            float total = 0f;
            foreach (Vector3Int waterPos in _waterBuffer)
            {
                total += TryAbsorb(waterPos, waterPos + TileDirection.DownDirection, false);
                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                    total += TryAbsorb(waterPos, waterPos + dir, true);
            }
            return total;
        }

        private float TryAbsorb(Vector3Int waterPos, Vector3Int tilePos, bool throughSide)
        {
            if (!WaterManager.Instance.GetWaterAmount(waterPos, out float available) || available <= 0f) return 0f;

            if (!GridManager.Instance.TryGetCell(tilePos, out GridCell tileCell)) return 0f;
            if (!_tileProperties.TryGetEntry(tileCell.Terrain, out TileEntry entry)) return 0f;

            float wetShare = throughSide ? Mathf.Min(available, 1f) : 1f;
            float rate = TileProperties.InfiltrationTilesPerHour(entry, tileCell.Moisture) * wetShare * _rateMultiplier;
            float wanted = Mathf.Min(available, Mathf.Min(rate, entry.Capacity - tileCell.Moisture));
            if (wanted <= 0f) return 0f;

            // What ConsumeWater really removed is what the block receives.
            float removed = WaterManager.Instance.ConsumeWater(waterPos, wanted);
            if (removed <= 0f) return 0f;

            tileCell.AddMoisture(removed);
            return removed;
        }

        // Moisture go down
        private void PlanDown(GridCell cell, TileEntry entry, List<Flow> flows)
        {
            float excess = cell.Moisture - entry.SpecificRetention;
            if (excess <= 0f) return;

            Vector3Int belowPos = cell.Position + TileDirection.DownDirection;
            if (!GridManager.Instance.TryGetCell(belowPos, out GridCell below)) return;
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
                if (!GridManager.Instance.TryGetCell(neighbourPos, out GridCell neighbour)) continue;   // no block here, the water stays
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
                float added = flow.To.AddMoisture(taken);
                flow.From.AddMoisture(taken - added);
                if (flow.IsDown) movedDown += added; else movedSideways += added;
            }
        }
    }
}