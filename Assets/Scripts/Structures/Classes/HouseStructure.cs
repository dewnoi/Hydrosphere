using Hydrosphere.Calendar;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.Labor;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class HouseStructure : PlayerStructure, IProducer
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

        // search area margin from edge of occupied.
        private const int k_WaterSearchAreaMargin = 3;
        private WaterPort _waterPort;
        private bool _shouldDraw = false;

        [SerializeField] private float _waterCursorWidth = 0.03f;
        private GridCursor _inputCursor;
        private GridCursor _outputCursor;

        private bool _isPreview;
        private bool _subscribedToTime;

        private void OnEnable() => TrySubscribeToTime();

        private void OnDisable()
        {
            if (_subscribedToTime && TimeManager.Instance != null)
                TimeManager.Instance.OnDayChanged -= ConsumeDailyWater;
            _subscribedToTime = false;

            _popupGate?.Close();
        }

        private void TrySubscribeToTime()
        {
            if (_subscribedToTime || TimeManager.Instance == null) return;
            TimeManager.Instance.OnDayChanged += ConsumeDailyWater;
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

            TryFillOccupant();
        }

        [ContextMenu("ConsumeDailyWater")]
        public void TriggerWaterConsume() => ConsumeDailyWater();

        private void ConsumeDailyWater()
        {
            if (_isPreview) return;
            if (OccupantCount == 0 || _waterPort.InputCell == null)
            {
                Debug.Log($"[House] : Do not consume [OccupantCount : {OccupantCount}], [InputCell : {_waterPort.InputCell}]");
                return;
            }

            float totalWaterNeeded = _waterConsumePerOccupantPerDay * OccupantCount;
            float demand = _useAsActualAmount? totalWaterNeeded : totalWaterNeeded / (WaterManager.TileMaxDepthMeters * WaterManager.TileFootprintAreaSquareMeters);

            float actual = _waterPort.Consume(demand);
            if (_waterPort.OutputCell != null) _waterPort.Return(actual, _returnedWaterQuality);

            float satisfactionRatio = Mathf.Clamp01(actual / demand);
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

        // For debugging purpose
        private void OnDrawGizmos()
        {
            if (_waterPort == null || GridManager.Instance == null) return;

            bool isPickingThis = TilePickerController.Instance != null
                && TilePickerController.Instance.IsPicking
                && TilePickerController.Instance.ActiveCandidates == _waterPort.Candidates;

            if (!_shouldDraw && !isPickingThis) return;

            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.5f);
            Vector3 cellSize = GridManager.Instance.CellSize;
            float halfX = cellSize.x * 0.5f;
            float halfY = cellSize.y * 0.5f;

            foreach (Vector3Int cell in _waterPort.Candidates)
            {
                Vector3 center = GridManager.Instance.CellToWorld(cell);
                Vector3 top = center + new Vector3(0f, halfY);
                Vector3 right = center + new Vector3(halfX, 0f);
                Vector3 bottom = center + new Vector3(0f, -halfY);
                Vector3 left = center + new Vector3(-halfX, 0f);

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

        private Action _onPickInputClicked;
        private Action _onPickOutputClicked;
        private PopupMenuGate<HouseStructure> _popupGate;

        private void Awake()
        {
            _onPickInputClicked = OnPickInput;
            _onPickOutputClicked = OnPickOutput;
            _popupGate = new PopupMenuGate<HouseStructure>(() => HouseMenuUIS.Instance, UpdateMenu, UpdateTooltip, HideWaterCursors, true);
        }

        private void OnPickInput()
        {
            _popupGate.Close();
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetInputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.OutputCell);
        }

        private void OnPickOutput()
        {
            _popupGate.Close();
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetOutputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.InputCell);
        }

        private void OnMouseEnter() => _popupGate.OnMouseEnter();
        private void OnMouseExit()  => _popupGate.OnMouseExit();

        private void OnMouseOver()
            => _popupGate.OnMouseOver(TilePickerController.IsInteractionBlocked);

        private void Update()
        {
            TrySubscribeToTime();
            _popupGate.Update(TilePickerController.IsInteractionBlocked);
        }

        private void UpdateTooltip()
        {
            (string line1, bool isHouseEmpty, float avgHappiness) = BuildDisplayInfo();

            HouseMenuUIS.Instance.ShowTooltip(
                ScreenPosition(), _data.StructureName, line1, $"Water require: {_waterConsumePerOccupantPerDay * OccupantCount} m3",
                avgHappiness, 0f, 1f, isHouseEmpty);

            _shouldDraw = true;
            UpdateWaterCursors();
        }

        private void UpdateMenu()
        {
            (string line1, bool isHouseEmpty, float avgHappiness) = BuildDisplayInfo();

            HouseMenuUIS.Instance.ShowMenu(
                ScreenPosition(), _data.StructureName, line1, $"Water require: {_waterConsumePerOccupantPerDay * OccupantCount} m3",
                avgHappiness, 0f, 1f, isHouseEmpty,
                _onPickInputClicked, _onPickOutputClicked);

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

        private Vector2 ScreenPosition()
            => Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position) : Vector2.zero;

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

        private const int k_MaxOccupants = 2;

        private readonly List<LaborUnit> _occupants = new List<LaborUnit>(k_MaxOccupants);

        public IReadOnlyList<LaborUnit> Occupants => _occupants;
        public int OccupantCount => _occupants.Count;
        public bool HasOccupantSpace => _occupants.Count < k_MaxOccupants;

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
            foreach (LaborUnit unit in _occupants.ToArray())
                RemoveOccupant(unit);

            _popupGate.Close();
        }
    }
}