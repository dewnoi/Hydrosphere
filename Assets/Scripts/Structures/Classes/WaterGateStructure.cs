using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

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

        private Vector3Int CellPosition => new Vector3Int(GridPosition.x, GridPosition.y, 0);

        private bool _isHovered;
        private bool _isMenuOpen;

        // only one popup show show at the same time
        private static WaterGateStructure _active;

        private Action<int> _onFlowStepChanged;

        private void Awake()
        {
            _onFlowStepChanged = OnFlowStepChanged;
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();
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
            if (GetComponent<PlacementPreview>() != null) return;

            WaterManager.Instance?.SetWaterLimiter(CellPosition, _flowMultiplier, _facingDirection.ToTileDirection());

            // we have to re trigger waterflow just in case it settled.
            WaterManager.Instance?.TriggerWaterFlow();
        }

        private void OnDestroy()
        {
            // If this only on preview, return
            if (GetComponent<PlacementPreview>() != null) return;

            WaterManager.Instance?.SetWaterLimiter(CellPosition);

            if (_active == this)
            {
                WaterGateMenuUIS.Instance?.Hide();
                _active = null;
            }
        }

        private void OnMouseEnter() => _isHovered = true;
        private void OnMouseExit()  => _isHovered = false;

        // right-clicked toggles the flow-control panel
        private void OnMouseOver()
        {
            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive) return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                _isMenuOpen = !_isMenuOpen;
                if (_isMenuOpen) Activate();
            }
        }

        private void Activate()
        {
            if (_active != null && _active != this)
                _active._isMenuOpen = false;

            _active = this;
        }

        private void CloseMenu()
        {
            _isMenuOpen = false;
            if (_active == this)
            {
                WaterGateMenuUIS.Instance?.Hide();
                _active = null;
            }
        }

        private void Update()
        {
            if (_active != this || WaterGateMenuUIS.Instance == null || !_isMenuOpen) return;

            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive)
            {
                CloseMenu();
                return;
            }

            UpdateMenu();
            CheckDismissClick();
        }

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

        private void CheckDismissClick()
        {
            bool dismissClick = Mouse.current.leftButton.wasPressedThisFrame
                              || (Mouse.current.rightButton.wasPressedThisFrame && !_isHovered);

            if (dismissClick && !WaterGateMenuUIS.Instance.ContainsScreenPoint(Mouse.current.position.ReadValue()))
            {
                CloseMenu();
            }
        }

        private Vector2 ScreenPosition() => Camera.main.WorldToScreenPoint(transform.position);

        private void FitCollider()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null)
            {
                col.size = sr.sprite.bounds.size;
                col.offset = sr.sprite.bounds.center;
            }
        }
    }
}
