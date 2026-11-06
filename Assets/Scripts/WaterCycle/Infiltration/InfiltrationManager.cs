using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Calendar;
using Hydrosphere.GridSystem;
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
        public float LastReturned { get; private set; } // Tiles back to water cells
        public float LastSeeped { get; private set; } // Tiles out of full blocks into a pit as new water

        public float RateMultiplier => _rateMultiplier;
        public float SeepageThreshold => _seepageThreshold;
        public float MinSeepageBatch => _minSeepageBatch;
        public int MaxSeepageRegionSize => _maxSeepageRegionSize;

        [SerializeField] private TileProperties _tileProperties;

        [Header("Speed")]
        [Tooltip("Raise it to make everything soak faster, lower it to slow it down.")]
        [Min(0f)] [SerializeField] private float _rateMultiplier = 1f;

        [Header("Seepage into pits")]
        [Tooltip("How full the drainable part of a block must be to count as full. A pit (empty cells at the same height) with full walls and a full floor seeps, and only the part above this level leaves.")]
        [Range(0.5f, 1f)] [SerializeField] private float _seepageThreshold = 0.9f;

        [Tooltip("Smallest amount (tiles) that is let out at once, so no tiny puddles are made.")]
        [Min(0f)] [SerializeField] private float _minSeepageBatch = 0.01f;

        [Tooltip("Most empty cells one pit can have.")]
        [Range(1, 64)] [SerializeField] private int _maxSeepageRegionSize = 16;

        [Header("Debug fill")]
        [Tooltip("Moisture that 'Fill All Blocks Moisture' fills every block up to.")]
        [Min(0f)] [SerializeField] private float _fillMoistureAmount = 1f;

        private const float k_TileVolumeCubicMeters = WaterManager.TileFootprintAreaSquareMeters * WaterManager.TileMaxDepthMeters;

        private Infiltration _infiltration;
        private WaterReturnSource _waterReturnSource;

        private readonly List<Vector3Int> _waterBuffer = new List<Vector3Int>(); // Use in loop
        private bool _subscribed;
        private GridManager _subscribedGrid;

        // Moisture that left the ground when a block was removed.
        public event System.Action<float> MoistureReleased;

        private bool IsReady =>
            _tileProperties != null
            && _infiltration != null
            && _waterReturnSource != null
            && WaterManager.Instance != null
            && GridManager.Instance != null
            && GridManager.Instance.TileManager != null; // Change when tile manager instance is available

        private void Awake()
        {
            Instance = this;
            _infiltration = GetComponent<Infiltration>();
            _waterReturnSource = GetComponent<WaterReturnSource>();
        }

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

            _waterReturnSource.BeginHour();
            _waterBuffer.Clear();
            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                _waterBuffer.Add(cell.GetPosition());

            float absorbed = 0f;
            foreach (Vector3Int waterPos in _waterBuffer)
            {
                absorbed += _infiltration.AbsorbFromSurface(waterPos);
                absorbed += _waterReturnSource.ExchangeThroughSides(waterPos);
            }

            _infiltration.MoveThroughSoil(out float movedDown, out float movedSideways);

            // Moisture back to water tiles
            float seeped = _waterReturnSource.SeepIntoPits();

            // Debug purpose only
            LastAbsorbed = absorbed;
            LastMovedDown = movedDown;
            LastMovedSideways = movedSideways;
            LastReturned = _waterReturnSource.ReturnedThisHour;
            LastSeeped = seeped;
        }

        // Run one hour of infiltration at once.
        [ContextMenu("Run Infiltration Now")]
        private void RunInfiltrationNow()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[InfiltrationManager] Not ready", this);
                return;
            }
            HandleHourChanged();
        }

        // Fill all block moisture for debug
        [ContextMenu("Fill All Blocks Moisture")]
        private void FillAllBlocksMoisture()
        {
            if (_tileProperties == null || GridManager.Instance == null || _infiltration == null)
            {
                Debug.LogWarning("[InfiltrationManager] Not ready", this);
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
            if (_infiltration == null) return 0f;
            return _infiltration.AddMoisture(cell, amount, quality);
        }

        // GridManager raises BlockRemoving then moisture goes back to the air.
        private void ReleaseMoisture(GridCell cell)
        {
            float moisture = cell.ReduceMoisture(cell.Moisture);
            if (moisture <= 0f) return;

            if (MoistureReleased != null)
            {
                MoistureReleased(moisture * k_TileVolumeCubicMeters);
                return;
            }
        }
    }
}