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

        // How much allow to pass 0 (closed) to 1 (fully open).
        [SerializeField] [Range(0f, 1f)] private float _flowMultiplier = 1f;
        public float FlowMultiplier => _flowMultiplier;

        private Vector3Int CellPosition => new Vector3Int(GridPosition.x, GridPosition.y, 0);

        private bool _isHovered;
        private bool _isMenuOpen;
        private Rect _menuRect;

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
        }

        private void OnMouseEnter() => _isHovered = true;
        private void OnMouseExit()  => _isHovered = false;

        // right-clicked toggles the flow-control panel
        private void OnMouseOver()
        {
            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive) return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
                _isMenuOpen = !_isMenuOpen;
        }

        private void Update()
        {
            if (!_isMenuOpen) return;

            bool dismissClick = Mouse.current.leftButton.wasPressedThisFrame
                              || (Mouse.current.rightButton.wasPressedThisFrame && !_isHovered);

            // input-click and mouse is outside the panel
            if (dismissClick && !_menuRect.Contains(GetGuiMousePosition()))
                _isMenuOpen = false;
        }

        private static Vector2 GetGuiMousePosition()
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            return new Vector2(mouse.x, Screen.height - mouse.y);
        }

        private void OnGUI()
        {
            if (_data == null || Camera.main == null) return;

            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive)
            {
                _isMenuOpen = false;
                return;
            }

            if (!_isMenuOpen) return;

            const float width = 180f;
            const float height = 78f;

            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);
            float centerX = screenPos.x;
            float bottomY = Screen.height - screenPos.y;

            _menuRect = new Rect(centerX - width / 2f, bottomY - height - 45f, width, height);
            GUI.Box(_menuRect, "");
            GUILayout.BeginArea(_menuRect);

            GUILayout.Label(_data.StructureName);
            GUILayout.Label($"Flow: {_flowMultiplier * 100f:0}%");

            float newValue = GUILayout.HorizontalSlider(_flowMultiplier, 0f, 1f);
            if (!Mathf.Approximately(newValue, _flowMultiplier))
                SetFlowMultiplier(newValue);

            GUILayout.EndArea();
        }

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
