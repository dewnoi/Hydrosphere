using Hydrosphere.Calendar;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class WaterPurifierStructure : PlayerStructure
    {
        private BuildableStructureData BuildData => (BuildableStructureData)_data;
        public IReadOnlyList<ResourceAmount> RequiredResource => BuildData.RequiredResource;

        // cubic meters
        [Header("Water")]
        [SerializeField] private float _purifyAmountPerDay = 1f;
        // for debugging purpose
        [SerializeField] private bool _useAsActualAmount = false;

        // search area margin from edge of occupied.
        private const int k_WaterSearchAreaMargin = 2;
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
                TimeManager.Instance.OnDayChanged -= PurifyDailyWater;
            _subscribedToTime = false;

            _popupGate?.Close();
        }

        private void TrySubscribeToTime()
        {
            if (_subscribedToTime || TimeManager.Instance == null) return;
            TimeManager.Instance.OnDayChanged += PurifyDailyWater;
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
        }

        [ContextMenu("PurifyDailyWater")]
        public void TriggerPurify() => PurifyDailyWater();

        private void PurifyDailyWater()
        {
            if (_isPreview) return;
            if (_waterPort.InputCell == null || _waterPort.OutputCell == null)
            {
                Debug.Log($"[WaterPurifier] : Do not purify [InputCell : {_waterPort.InputCell}], [OutputCell : {_waterPort.OutputCell}]");
                return;
            }

            // Don't take in water that can't be let out again, or it would disappear
            if (!_waterPort.IsOutputFree)
            {
                Debug.Log($"[WaterPurifier] : Output {_waterPort.OutputCell} is blocked by a structure, not purifying");
                return;
            }

            float demand = _useAsActualAmount
                ? _purifyAmountPerDay
                : _purifyAmountPerDay / (WaterManager.TileMaxDepthMeters * WaterManager.TileFootprintAreaSquareMeters);

            float actual = _waterPort.Consume(demand);
            _waterPort.Return(actual, 1f);

            if (_useAsActualAmount)
                Debug.Log($"[WaterPurifier] : Purified {actual} / {_purifyAmountPerDay} (ratio)");
            else
                Debug.Log($"[WaterPurifier] : Purified {actual * WaterManager.TileMaxDepthMeters * WaterManager.TileFootprintAreaSquareMeters} / {_purifyAmountPerDay} m3");
        }

        private Action _onPickInputClicked;
        private Action _onPickOutputClicked;
        private PopupMenuGate<WaterPurifierStructure> _popupGate;

        private void Awake()
        {
            _onPickInputClicked = OnPickInput;
            _onPickOutputClicked = OnPickOutput;
            _popupGate = new PopupMenuGate<WaterPurifierStructure>(() => WaterPurifierMenuUIS.Instance, UpdateMenu, UpdateTooltip, HideWaterCursors, toggleOnRightClick: true);
        }

        private void HideWaterCursors()
        {
            _shouldDraw = false;
            if (_inputCursor == null) return;

            _inputCursor.SetVisible(false);
            _outputCursor.SetVisible(false);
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

        private void UpdateTooltip()
        {
            WaterPurifierMenuUIS.Instance.ShowTooltip(ScreenPosition(), _data.StructureName, FirstStatusLine(), SecondStatusLine());
            _shouldDraw = true;
            UpdateWaterCursors();
        }

        private void UpdateMenu()
        {
            WaterPurifierMenuUIS.Instance.ShowMenu(ScreenPosition(), _data.StructureName, FirstStatusLine(), SecondStatusLine(),
                _onPickInputClicked, _onPickOutputClicked);
            _shouldDraw = true;
            UpdateWaterCursors();
        }

        private string FirstStatusLine()  => $"Purify per day: {_purifyAmountPerDay}";
        private string SecondStatusLine() => $"In: {(_waterPort.InputCell == null ? "none" : "set")} Out: {(_waterPort.OutputCell == null ? "none" : "set")}";

        private Vector2 ScreenPosition()
            => Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position) : Vector2.zero;

        // For debugging purpose
        private void OnDrawGizmos()
        {
            if (_waterPort == null || GridManager.Instance == null) return;

            bool isPickingThis = TilePickerController.Instance != null
                && TilePickerController.Instance.IsPicking
                && TilePickerController.Instance.ActiveCandidates == _waterPort.Candidates;

            if (!_shouldDraw && !isPickingThis) return;

            Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.5f);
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

        private void Update()
        {
            TrySubscribeToTime();
            _popupGate.Update(TilePickerController.IsInteractionBlocked);
        }

        private void UpdateWaterCursors()
        {
            if (_inputCursor == null || GridManager.Instance == null) return;

            ShowCursor(_inputCursor, _waterPort.InputCell, Color.green);
            ShowCursor(_outputCursor, _waterPort.OutputCell, Color.red);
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
    }
}
