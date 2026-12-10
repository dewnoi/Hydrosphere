using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;
using Hydrosphere.Labor;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using Hydrosphere.UI;

namespace Hydrosphere.Controller
{
    /// <summary>
    /// Terrain editing in Grid mode (T key): left click places a block on top of the column under the mouse,
    /// or next to the block when the mouse is over its side. Right click removes the top block.
    /// The cursor is green when a block can be placed there.
    /// </summary>
    public class GridController : ModeController
    {
        private const string k_CursorObjectName = "GridCursor";
        private const string k_OrderMarkerName = "DigOrder_";

        private enum DigKind
        {
            Add,
            Remove
        }

        private class DigOrder
        {
            public DigKind Kind;
            public TerrainType Terrain;
            public LaborJob Job;
            public GridCursor Marker;
        }

        [SerializeField] private TerrainType _placeTerrain = TerrainType.Loam;
        [SerializeField] private float _cursorWidth = 0.03f;

        [Header("Dig jobs")]
        [SerializeField] [Min(0f)] private float _digWorkMinutes = 3f;
        [SerializeField] [Min(0f)] private float _digEnergyCost = 3f;

        [SerializeField] private Color _addOrderColor = new Color(1f, 0.9f, 0.2f);
        [SerializeField] private Color _removeOrderColor = new Color(1f, 0.5f, 0.1f);

        [SerializeField] private bool _devMode = false;

        public WaterManager WaterManager;
        private GridCursor _cursor;

        // one dig order per column by Vector2Int
        private readonly Dictionary<Vector2Int, DigOrder> _orders = new Dictionary<Vector2Int, DigOrder>();

        protected override GameMode ActiveMode => GameMode.Grid;

        protected override void Start()
        {
            base.Start();

            _cursor = new GridCursor(k_CursorObjectName, _cursorWidth);
            _cursor.SetVisible(_isActive);
        }

        private void Update()
        {
            if (!_isActive) return;
            if (GameInput.IsBlocked) return;
            if (Mouse.current == null) return;
            if (UIPointer.IsOverUI(Mouse.current.position.ReadValue()))
            { 
                _cursor.SetVisible(false);
                return;
            }
            
            _cursor.SetVisible(true);

            CellHit hit = GetMouseHit();

            if (!_gridManager.IsInsideMap(hit.Column))
            {
                _cursor.SetVisible(false);
                RefreshMarkers();
                return;
            }

            _cursor.SetVisible(true);
            Color color = _gridManager.CanPlaceBlock(hit) ? Color.green : Color.red;

            if (hit.IsSide)
            {
                _cursor.ShowFace(_gridManager.CellToWorldAtHeight(hit.Column, hit.Level), _gridManager.CellSize, hit.Face, color);
            }
            else
                _cursor.Show(_gridManager.CellToWorld(hit.Column), _gridManager.CellSize, color);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                HandleClick(hit, DigKind.Add);

            if (Mouse.current.rightButton.wasPressedThisFrame)
                HandleClick(hit, DigKind.Remove);

            RefreshMarkers();
        }

        protected override void SetActive(bool active)
        {
            base.SetActive(active);
            _cursor?.SetVisible(active);

            foreach (DigOrder order in _orders.Values)
                order.Marker.SetVisible(active);
        }

        private void HandleClick(CellHit hit, DigKind kind)
        {
            Vector2Int column = kind == DigKind.Add ? hit.PlaceColumn : hit.Column;
            LaborJobQueue jobQueue = LaborManager.Instance?.Jobs;

            if (jobQueue == null || _devMode )
            {
                Apply(hit, kind, _placeTerrain);
                return;
            }

            if (_orders.TryGetValue(column, out DigOrder existing))
            {
                if (existing.Kind != kind) jobQueue.Cancel(existing.Job);
                return;
            }

            if (!CanApply(hit, kind)) return;

            DigOrder order = new DigOrder
            {
                Kind = kind,
                Terrain = _placeTerrain,
                Marker = new GridCursor(k_OrderMarkerName + column, _cursorWidth, transform)
            };

            order.Job = new LaborJob(JobType.Dig, column, _digWorkMinutes, _digEnergyCost, stopNextToTarget: true)
            {
                IsValid = () => CanApply(hit, kind),
                OnCompleted = (job, multiplier) =>
                {
                    RemoveOrder(column);
                    Apply(hit, kind, order.Terrain);
                },
                OnCancelled = _ => RemoveOrder(column)
            };

            _orders[column] = order;
            order.Marker.SetVisible(_isActive);
            RefreshMarker(column, order);

            jobQueue.Enqueue(order.Job);
        }

        private bool CanApply(CellHit hit, DigKind kind)
            => kind == DigKind.Add ? _gridManager.CanPlaceBlock(hit) : _gridManager.CanRemoveBlock(hit.Column);

        private void Apply(CellHit hit, DigKind kind, TerrainType terrain)
        {
            if (kind == DigKind.Add) _gridManager.PlaceBlock(hit, terrain);
            else _gridManager.RemoveBlock(hit.Column);
        }

        private void RemoveOrder(Vector2Int column)
        {
            if (!_orders.TryGetValue(column, out DigOrder order)) return;

            order.Marker.Destroy();
            _orders.Remove(column);
        }

        private void RefreshMarkers()
        {
            foreach (KeyValuePair<Vector2Int, DigOrder> pair in _orders)
                RefreshMarker(pair.Key, pair.Value);
        }

        private void RefreshMarker(Vector2Int column, DigOrder order)
        {
            Color color = order.Kind == DigKind.Add ? _addOrderColor : _removeOrderColor;
            order.Marker.Show(_gridManager.CellToWorld(column), _gridManager.CellSize, color);
        }
    }
}