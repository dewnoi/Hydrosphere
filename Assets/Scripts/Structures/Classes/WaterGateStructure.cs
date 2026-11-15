using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Controller;
using Hydrosphere.Water;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Structures
{
    public class WaterGateStructure : PlayerStructure, IProducer, IConsumer, IFlowConnector
    {
        // This special structure is allowed to be place on water.
        private ProducerConsumerStructureData WaterGateData => (ProducerConsumerStructureData)_data;

        // NOTE : RequiredResource exist in this state for visualizing what we have to do next
        public IReadOnlyList<ResourceAmount> RequiredResource => WaterGateData.RequiredResource;
        public IReadOnlyList<ResourceAmount> Inputs => WaterGateData.Inputs;

        public List<Vector2Int> OutflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, _facingDirection);
        public List<Vector2Int> InflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, DirectionUtility.GetOppositeDirection(_facingDirection));

        public ResourceType OutputType => WaterGateData.OutputType;

        // flow set using slider int  0-5 each step is 20%
        private const int k_FlowSteps = 5;

        // How much allow to pass 0 (closed) to 1 (fully open).
        [SerializeField] [Range(0f, 1f)] private float _flowMultiplier = 1f;
        public float FlowMultiplier => _flowMultiplier;

        // The water cell the gate controls: the one right above the ground at the gate's origin.
        // Set in Initialize, while GridManager still exists (it may be gone first when the scene unloads).
        private Vector3Int CellPosition { get; set; }

        private Action<int> _onFlowStepChanged;
        private PopupMenuGate<WaterGateStructure> _popupGate;
        private bool _isPreview;

        private void Awake()
        {
            _onFlowStepChanged = OnFlowStepChanged;
            _popupGate = new PopupMenuGate<WaterGateStructure>(() => WaterGateMenuUIS.Instance, UpdateMenu, toggleOnRightClick: true);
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

            // WaterManager wakes the water here itself, so the new limit applies even if the water had settled.
            WaterManager.Instance?.SetWaterLimiter(CellPosition, _flowMultiplier, _facingDirection.ToTileDirection());
        }

        private void OnDestroy()
        {
            // If this only on preview, return
            if (_isPreview) return;

            WaterManager.Instance?.RemoveWaterLimiter(CellPosition);

            _popupGate.Close();
        }

        private void OnMouseEnter() => _popupGate.OnMouseEnter();
        private void OnMouseExit()  => _popupGate.OnMouseExit();

        // right-clicked toggles the flow-control panel
        private void OnMouseOver()
            => _popupGate.OnMouseOver(TilePickerController.IsInteractionBlocked);

        private void Update()
            => _popupGate.Update(TilePickerController.IsInteractionBlocked);

        private void UpdateMenu()
        {
            int step = Mathf.RoundToInt(_flowMultiplier * k_FlowSteps);
            WaterGateMenuUIS.Instance.ShowMenu(
                ScreenPosition(),
                _data.StructureName,
                $"Flow: {_flowMultiplier * 100f:0}%",
                "",
                step, 0, k_FlowSteps,
                _onFlowStepChanged);
        }

        private Vector2 ScreenPosition()
            => Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position) : Vector2.zero;
    }
}
