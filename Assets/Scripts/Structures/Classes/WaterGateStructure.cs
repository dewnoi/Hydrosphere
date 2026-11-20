using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using Hydrosphere.UI;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Structures
{
    public class WaterGateStructure : PlayerStructure, IProducer, IConsumer, IFlowConnector, IPopupTarget
    {
        // This special structure is allowed to be place on water.
        private ProducerConsumerStructureData WaterGateData => (ProducerConsumerStructureData)_data;

        // NOTE : RequiredResource exist in this state for visualizing what we have to do next
        public IReadOnlyList<ResourceAmount> RequiredResource => WaterGateData.RequiredResource;
        public IReadOnlyList<ResourceAmount> Inputs => WaterGateData.Inputs;

        // Only cells level with the gate's surface or lower, ground higher than that blocks the cell.
        public List<Vector2Int> OutflowCells => GetOpenCells(_facingDirection);
        public List<Vector2Int> InflowCells => GetOpenCells(DirectionUtility.GetOppositeDirection(_facingDirection));

        public ResourceType OutputType => WaterGateData.OutputType;

        // flow set using slider int  0-5 each step is 20%
        private const int k_FlowSteps = 5;

        // How much allow to pass 0 (closed) to 1 (fully open).
        [SerializeField] [Range(0f, 1f)] private float _flowMultiplier = 1f;
        public float FlowMultiplier => _flowMultiplier;

        // The water cell the gate controls: the one right above the ground at the gate's origin.
        // Set in Initialize, while GridManager still exists (it may be gone first when the scene unloads).
        private Vector3Int CellPosition { get; set; }

        private readonly WaterGatePopupViewModel _popupViewModel = new WaterGatePopupViewModel();
        private bool _isPreview;

        private void Awake()
        {
            _popupViewModel.SetStep = OnFlowStepChanged;
            _popupViewModel.MaxStep = k_FlowSteps;
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            int groundHeight = GridManager.Instance != null ? GridManager.Instance.GetGroundHeight(gridPosition) : 0;
            CellPosition = new Vector3Int(gridPosition.x, gridPosition.y, groundHeight + 1);
            FitCollider();
            _isPreview = GetComponent<PlacementPreview>() != null;
            ApplyFlowLimiter();
            SetFlowMultiplier(0f);
        }

        // adjust water flow rate.
        public void SetFlowMultiplier(float multiplier)
        {
            _flowMultiplier = Mathf.Clamp01(multiplier);
            ApplyFlowLimiter();
        }

        private void OnFlowStepChanged(int step)
        {
            SetFlowMultiplier(step / (float)k_FlowSteps);
        }

        private void ApplyFlowLimiter()
        {
            // If this only on preview, return
            if (_isPreview) return;

            WaterManager.Instance?.SetWaterLimiter(CellPosition, _flowMultiplier, _facingDirection.ToTileDirection());
        }

        private List<Vector2Int> GetOpenCells(CardinalDirection side)
        {
            List<Vector2Int> cells = new List<Vector2Int>(DirectionUtility.GetEdgeCells(Size, GridPosition, side));
            cells.RemoveAll(IsFlowCellBlocked);
            return cells;
        }

        private bool IsFlowCellBlocked(Vector2Int column)
        {
            GridManager grid = GridManager.Instance;
            return grid != null && grid.GetGroundHeight(column) > grid.GetSurfaceHeight(GridPosition);
        }

        // the rest in OnDestroy since ApplyFlow and SetFlow need somework after proper placing technique.
        // NOTE : for now its complicate and far outside scope to implement symmetrical OnEnable/Disable (please remove this after done)
        private void OnDisable()
        {
            PopupManager.Release(this);
        }

        private void OnDestroy()
        {
            // If this only on preview, return
            if (_isPreview) return;

            WaterManager.Instance?.RemoveWaterLimiter(CellPosition);
        }

        public Vector3 AnchorWorldPosition => transform.position;

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = _data.StructureName;
            tooltip.AddLine(FlowText());
        }

        public bool HasPopup => true;

        public PopupViewModel GetPopup()
        {
            _popupViewModel.ClearText();
            _popupViewModel.Head = _data.StructureName;
            _popupViewModel.AddLine(FlowText());
            _popupViewModel.Step = Mathf.RoundToInt(_flowMultiplier * k_FlowSteps);
            return _popupViewModel;
        }

        public void OnPopupShown() { }
        public void OnPopupHidden() { }

        private string FlowText() => $"Flow: {_flowMultiplier * 100f:0}%";
    }
}