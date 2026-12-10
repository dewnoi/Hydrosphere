using Hydrosphere.Calendar;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class WaterPurifierStructure : PlayerStructure, IPopupTarget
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

            PopupManager.Release(this);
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

        private readonly WaterPortPopupViewModel _popupViewModel = new WaterPortPopupViewModel();

        private void Awake()
        {
            _popupViewModel.PickInput = OnPickInput;
            _popupViewModel.PickOutput = OnPickOutput;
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
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetInputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.OutputCell);
        }

        private void OnPickOutput()
        {
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetOutputCell(cell),
                isValid: cell => WaterPort.IsAvailable(cell) && cell != _waterPort.InputCell);
        }

        public Vector3 AnchorWorldPosition => transform.position;

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = _data.StructureName;
            tooltip.AddLine(FirstStatusLine());
            tooltip.AddMinorLine(SecondStatusLine());
        }

        public bool HasPopup => true;

        public PopupViewModel GetPopup()
        {
            _popupViewModel.ClearText();
            _popupViewModel.Head = _data.StructureName;
            _popupViewModel.AddLine(FirstStatusLine());
            _popupViewModel.AddMinorLine(SecondStatusLine());
            _popupViewModel.HasProgress = false;
            return _popupViewModel;
        }

        // once per show.
        public void OnPopupShown() => ShowWaterCursors();
        public void OnPopupHidden() => HideWaterCursors();

        private void ShowWaterCursors()
        {
            _shouldDraw = true;
            UpdateWaterCursors();
        }

        private string FirstStatusLine()  => $"Purify per day: {_purifyAmountPerDay}";
        private string SecondStatusLine() => $"In: {(_waterPort.InputCell == null ? "none" : "set")} Out: {(_waterPort.OutputCell == null ? "none" : "set")}";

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

        // Change to make it work with update from base class
        protected override void Update()
        {
            base.Update();
            TrySubscribeToTime();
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
            cursor.Show(GridManager.Instance.CellToWorldAtHeight(column, cell.Value.z), GridManager.Instance.CellSize, color);
            cursor.SetVisible(true);
        }
    }
}