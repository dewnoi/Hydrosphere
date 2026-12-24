using Hydrosphere.Calendar;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using System;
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

        [SerializeField] private Color _waterAreaColor = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] private Color _pickableColor = new Color(0.1f, 1f, 0.3f, 0.45f);
        [SerializeField] private Color _blockedColor = new Color(1f, 0.15f, 0.15f, 0.3f);
        [SerializeField] [Range(0.1f, 1f)] private float _waterAreaCellScale = 0.9f;
        private GridAreaOverlay _areaOverlay;
        private Func<Vector3Int, bool> _canPick;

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
                _areaOverlay = new GridAreaOverlay($"{name}_WaterAreaOverlay", transform);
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
            _canPick = _waterPort.CanSetInput;
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetInputCell(cell),
                isValid: _canPick);
        }

        private void OnPickOutput()
        {
            _canPick = _waterPort.CanSetOutput;
            TilePickerController.Instance?.BeginPick(_waterPort.Candidates, cell => _waterPort.TrySetOutputCell(cell),
                isValid: _canPick);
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

        private bool IsPickingThis => TilePickerController.Instance != null
            && TilePickerController.Instance.IsPicking
            && TilePickerController.Instance.ActiveCandidates == _waterPort.Candidates;

        private Color GetAreaColor(Vector3Int cell)
        {
            if (!IsPickingThis) return _waterAreaColor;
            return _canPick(cell) ? _pickableColor : _blockedColor;
        }

        private void UpdateAreaOverlay()
        {
            if (_areaOverlay == null) return;

            if (!_shouldDraw && !IsPickingThis) _areaOverlay.Hide();
            else if (!_areaOverlay.IsVisible) _areaOverlay.Show(_waterPort.AreaCells, GetAreaColor, _waterAreaCellScale);
            else _areaOverlay.Refresh();
        }

        // Change to make it work with update from base class
        protected override void Update()
        {
            base.Update();
            TrySubscribeToTime();
            UpdateAreaOverlay();
        }

        private void OnDestroy() => _areaOverlay?.Destroy();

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