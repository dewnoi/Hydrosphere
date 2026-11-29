using Hydrosphere.Calendar;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.Labor;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class HouseStructure : PlayerStructure, IProducer, IPopupTarget
    {
        private BuildableStructureData BuildData => (BuildableStructureData)_data;
        private ProducerStructureData ProducerData => (ProducerStructureData)_data;

        // Allow to Count, access index but not Add or Remove
        public IReadOnlyList<ResourceAmount> RequiredResource => BuildData.RequiredResource;

        public ResourceType OutputType => ProducerData.OutputType;

        // cubic meters
        [Header("Water")]
        [SerializeField] private float _waterConsumePerOccupantPerDay = 0.3f;
        // for debuggin purpose
        [SerializeField] private bool _useAsActualAmount = false;
        // Water returned quality
        [SerializeField] [Range(0f, 1f)] private float _returnedWaterQuality = 0.5f;

        [Header("Happiness")]
        [SerializeField] private float _maxHappinessChangePerDay = 10f;
        [SerializeField] private float _neutralSatisfactionRatio = 0.7f;
        // Percentage points lost every game hour at full flood, scaled by the flood fraction
        [SerializeField] private float _maxFloodHappinessLossPerHour = 2f;

        // search area margin from edge of occupied.
        private const int k_WaterSearchAreaMargin = 3;
        private WaterPort _waterPort;
        private bool _shouldDraw = false;

        [SerializeField] private float _waterCursorWidth = 0.03f;
        private GridCursor _inputCursor;
        private GridCursor _outputCursor;

        private bool _isPreview;
        private bool _subscribedToTime;

        [Header("Occupants")]
        [SerializeField] [Min(1)] private int _maxOccupants = 2;
        private readonly List<LaborUnit> _occupants = new List<LaborUnit>();

        private readonly WaterPortPopupViewModel _popupViewModel = new WaterPortPopupViewModel();

        private void OnEnable() => TrySubscribeToTime();

        private void OnDisable()
        {
            if (_subscribedToTime && TimeManager.Instance != null)
            {
                TimeManager.Instance.OnDayChanged -= ConsumeDailyWater;
                TimeManager.Instance.OnHourChanged -= ApplyFloodLoss;
            }
            _subscribedToTime = false;

            PopupManager.Release(this);
        }

        private void TrySubscribeToTime()
        {
            if (_subscribedToTime || TimeManager.Instance == null) return;
            TimeManager.Instance.OnDayChanged += ConsumeDailyWater;
            TimeManager.Instance.OnHourChanged += ApplyFloodLoss;
            _subscribedToTime = true;
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();

            _isPreview = GetComponent<PlacementPreview>() != null;
            _waterPort = new WaterPort(Size, GridPosition, k_WaterSearchAreaMargin);

            if (!_isPreview)
            {
                _inputCursor = new GridCursor($"{name}_WaterInputCursor", _waterCursorWidth, transform);
                _outputCursor = new GridCursor($"{name}_WaterOutputCursor", _waterCursorWidth, transform);
            }

            if (!_isPreview)
            {
                IsPlaced = true;
                ClaimSceneOccupants();
            }
        }

        public bool IsPlaced { get; private set; }

        // Level start: labor whose Assigned Home was set to this house in the scene
        private void ClaimSceneOccupants()
        {
            LaborManager manager = LaborManager.Instance;
            if (manager == null) return;

            IReadOnlyList<LaborUnit> units = manager.AllUnits;
            for (int i = 0; i < units.Count; i++)
                if (units[i] != null && units[i].IsLabor && units[i].AssignedHome == this) ClaimOccupant(units[i]);
        }

        public void ClaimOccupant(LaborUnit unit)
        {
            if (unit == null || _occupants.Contains(unit)) return;

            if (!HasOccupantSpace)
            {
                Debug.LogWarning($"[House] {name} is full, {unit.name} stays homeless");
                unit.ClearAssignedHome();
                return;
            }

            _occupants.Add(unit);
            unit.SetAssignedHome(this);
            Debug.Log($"[House] {unit.DisplayName} starts in {name}");
        }

        [ContextMenu("ConsumeDailyWater")]
        public void TriggerWaterConsume() => ConsumeDailyWater();

        private void ConsumeDailyWater()
        {
            if (_isPreview) return;
            if (OccupantCount == 0)
            {
                Debug.Log("[House] : Do not consume, house is empty");
                return;
            }

            float totalWaterNeeded = _waterConsumePerOccupantPerDay * OccupantCount;
            float demand = _useAsActualAmount? totalWaterNeeded : totalWaterNeeded / (WaterManager.TileMaxDepthMeters * WaterManager.TileFootprintAreaSquareMeters);

            // if no input cell, Consume returns 0.
            float actual = _waterPort.Consume(demand);
            if (_waterPort.OutputCell != null) _waterPort.Return(actual, _returnedWaterQuality);

            // demand 0 means nothing is needed, so fully satisfied instead of 0/0.
            float satisfactionRatio = demand > 0f ? Mathf.Clamp01(actual / demand) : 1f;
            float happinessProduce = ComputeHappinessProduce(satisfactionRatio);
            ApplyHappinessToOccupants(happinessProduce);

            if (_useAsActualAmount)
                Debug.Log($"[House] : Consumed {actual} / {totalWaterNeeded} (ratio), satisfaction {satisfactionRatio:P0}, happiness {happinessProduce}");
            else
                Debug.Log($"[House] : Consumed {actual * WaterManager.TileMaxDepthMeters * WaterManager.TileFootprintAreaSquareMeters} / {totalWaterNeeded} m3, satisfaction {satisfactionRatio:P0}, happiness {happinessProduce}");
        }

        private float ComputeHappinessProduce(float satisfactionRatio)
        {
            // case below
            if (satisfactionRatio <= _neutralSatisfactionRatio)
                return Mathf.Lerp(-_maxHappinessChangePerDay, 0f, satisfactionRatio / _neutralSatisfactionRatio);

            // case above
            float aboveNeutral = (satisfactionRatio - _neutralSatisfactionRatio) / (1f - _neutralSatisfactionRatio);
            return Mathf.Lerp(0f, _maxHappinessChangePerDay, aboveNeutral);
        }

        private void ApplyHappinessToOccupants(float deltaPercentagePoints)
        {
            float delta = deltaPercentagePoints / 100f;
            for (int i = 0; i < _occupants.Count; i++)
                _occupants[i].SetHappiness(_occupants[i].Happiness + delta);
        }

        // Flood effect every game hour
        private void ApplyFloodLoss()
        {
            if (_isPreview || !IsFlooded) return;

            ApplyHappinessToOccupants(-_maxFloodHappinessLossPerHour * FloodFraction);
        }

        // For debugging purpose
        private void OnDrawGizmos()
        {
            if (_waterPort == null || GridManager.Instance == null) return;

            bool isPickingThis = TilePickerController.Instance != null
                && TilePickerController.Instance.IsPicking
                && TilePickerController.Instance.ActiveCandidates == _waterPort.Candidates;

            if (!_shouldDraw && !isPickingThis) return;

            Gizmos.color = new Color(0f, 0f, 0f, 1f);
            Vector3 cellSize = GridManager.Instance.CellSize;
            float halfWidth = cellSize.x * 0.5f;
            float halfHeight = cellSize.y * 0.5f;

            foreach (Vector3Int cell in _waterPort.Candidates)
            {
                Vector3 bottom = GridManager.Instance.CellToWorld(cell);

                Vector3 center = bottom + new Vector3(0f, halfHeight, 0f);

                Vector3 top    = center + new Vector3(0f, halfHeight, 0f);
                Vector3 right  = center + new Vector3(halfWidth, 0f, 0f);
                Vector3 left   = center - new Vector3(halfWidth, 0f, 0f);

                Gizmos.DrawLine(top, right);
                Gizmos.DrawLine(right, bottom);
                Gizmos.DrawLine(bottom, left);
                Gizmos.DrawLine(left, top);
            }
        }

        private void UpdateWaterCursors()
        {
            if (_inputCursor == null || GridManager.Instance == null) return;

            ShowCursor(_inputCursor, _waterPort.InputCell, Color.green);
            ShowCursor(_outputCursor, _waterPort.OutputCell, Color.red);
        }

        private void HideWaterCursors()
        {
            _shouldDraw = false;
            if (_inputCursor == null) return;

            _inputCursor.SetVisible(false);
            _outputCursor.SetVisible(false);
        }

        private void ShowCursor(GridCursor cursor, Vector3Int? cell, Color color)
        {
            if (cell == null)
            {
                cursor.SetVisible(false);
                return;
            }

            Vector2Int column = new Vector2Int(cell.Value.x, cell.Value.y);
            cursor.Show(GridManager.Instance.CellToWorld(column), GridManager.Instance.CellSize, color);
            cursor.SetVisible(true);
        }

        private void Awake()
        {
            _popupViewModel.PickInput = OnPickInput;
            _popupViewModel.PickOutput = OnPickOutput;
        }

        private void OnPickInput()
        {
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetInputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.OutputCell);
        }

        private void OnPickOutput()
        {
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetOutputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.InputCell);
        }

        // Change to make it work with update from base class
        protected override void Update()
        {
            base.Update();
            TrySubscribeToTime();
        }

        public Vector3 AnchorWorldPosition => transform.position;

        public void FillTooltip(TooltipViewModel tooltip)
        {
            (string line1, bool isHouseEmpty, float avgHappiness) = BuildDisplayInfo();

            tooltip.Head = _data.StructureName;
            tooltip.AddLine(line1);
            if (!isHouseEmpty) tooltip.AddLine(HappinessText(avgHappiness));
            tooltip.AddMinorLine(WaterRequireText());
        }

        public bool HasPopup => true;

        public PopupViewModel GetPopup()
        {
            (string line1, bool isHouseEmpty, float avgHappiness) = BuildDisplayInfo();

            _popupViewModel.ClearText();
            _popupViewModel.Head = _data.StructureName;
            _popupViewModel.AddLine(line1);
            _popupViewModel.AddMinorLine(WaterRequireText());
            _popupViewModel.HasProgress = !isHouseEmpty;
            _popupViewModel.Progress = avgHappiness;
            _popupViewModel.ProgressTitle = HappinessText(avgHappiness);
            return _popupViewModel;
        }

        // once per show.
        public void OnPopupShown() => ShowWaterCursors();
        public void OnPopupHidden() => HideWaterCursors();

        private string WaterRequireText() => $"Water require: {_waterConsumePerOccupantPerDay * OccupantCount} m3";
        private static string HappinessText(float happiness) => $"Happiness {Mathf.RoundToInt(happiness * 100f)}%";

        private void ShowWaterCursors()
        {
            _shouldDraw = true;
            UpdateWaterCursors();
        }

        private (string line1, bool isHouseEmpty, float avgHappiness) BuildDisplayInfo()
        {
            string line1 = BuildOccupantsLine();
            bool isHouseEmpty = line1 == null;
            if (isHouseEmpty) line1 = "Empty";

            return (line1, isHouseEmpty, GetAverageHappiness());
        }

        private float GetAverageHappiness()
        {
            if (_occupants.Count == 0) return 0f;

            float sum = 0f;
            for (int i = 0; i < _occupants.Count; i++)
                sum += _occupants[i].Happiness;

            return sum / _occupants.Count;
        }

        private string BuildOccupantsLine()
        {
            if (_occupants.Count == 0) return null;

            string names = _occupants[0].DisplayName;
            for (int i = 1; i < _occupants.Count; i++)
                names += ", " + _occupants[i].DisplayName;

            return names;
        }

        // pull homeless labor from the pool, try with same species first.
        public void TryFillOccupant()
        {
            if (_isPreview) return;

            while (HasOccupantSpace)
            {
                LaborSpecies? preferredSpecies = _occupants.Count > 0 ? _occupants[0].Species : (LaborSpecies?)null;
                LaborUnit unit = LaborManager.Instance?.FindHomelessLabor(preferredSpecies);
                if (unit == null || !AddOccupant(unit)) break;
            }
        }

        public IReadOnlyList<LaborUnit> Occupants => _occupants;
        public int OccupantCount => _occupants.Count;
        public int MaxOccupants => _maxOccupants;
        public bool HasOccupantSpace => _occupants.Count < _maxOccupants;

        // Real house (not the placement preview) with a free slot
        public bool CanTakeOccupant => !_isPreview && HasOccupantSpace;

        // Add occupant or move into house.
        public bool AddOccupant(LaborUnit unit)
        {
            if (unit == null || !HasOccupantSpace || _occupants.Contains(unit)) return false;

            if (unit.HasHome && unit.AssignedHome == this) return true;
            unit.AssignedHome?.RemoveOccupant(unit);

            _occupants.Add(unit);
            unit.SetAssignedHome(this);
            return true;
        }

        public bool RemoveOccupant(LaborUnit unit)
        {
            if (!_occupants.Remove(unit)) return false;

            if (unit.AssignedHome == this) unit.ClearAssignedHome();
            return true;
        }

        private void OnDestroy()
        {
            LaborUnit[] occupants = _occupants.ToArray();
            foreach (LaborUnit unit in occupants)
                RemoveOccupant(unit);

            // Scene closing or play stopping: not a real house loss
            if (_isPreview || !Application.isPlaying || !gameObject.scene.isLoaded) return;

            foreach (LaborUnit unit in occupants)
                if (unit != null) unit.OnHouseLost(this);
        }
    }
}