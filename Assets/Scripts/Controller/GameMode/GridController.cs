using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Controller
{
    /// <summary>
    /// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
    /// Activated via GameModeManager (T key)
    /// </summary>
    public class GridController : ModeController
    {
        private const string k_CursorObjectName = "GridCursor";

        [SerializeField] private Vector2Int _testSize = new Vector2Int(1, 1);
        [SerializeField] private float _cursorWidth = 0.03f;

        public WaterManager WaterManager;
        private GridCursor _cursor;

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
            if (Mouse.current == null) return;

            Vector2Int cell = GetMouseCell();
            int surfaceHeight = _gridManager.TileManager.GetSurfaceHeight(cell);
            bool isEmptyColumn = surfaceHeight < 0;

            // Empty column: placement sits on the floor (z=0), never z=-1
            Vector3Int cell3D = new Vector3Int(cell.x, cell.y, Mathf.Max(0, surfaceHeight));

            // New ground only on an empty, dry column. Stacking on existing ground is ElevateColumn's job.
            bool canPlace = isEmptyColumn
                && !_gridManager.IsCellBlocked(cell3D)
                && !_gridManager.TileManager.HasWaterTile(cell3D);

            _cursor.Show(_gridManager.CellToWorld(cell), _gridManager.CellSize, canPlace ? Color.green : Color.red);

            if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
            {
                _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
                Debug.Log($"[GridController] Placed at cell {cell}");
            }

            // Removes the top block only; the z=0 floor is never removed
            if (Mouse.current.rightButton.wasPressedThisFrame && !isEmptyColumn)
            {
                if (_gridManager.RemoveGrid(cell3D))
                    Debug.Log($"[GridController] Removed top block at cell {cell}");
                else if (_gridManager.IsCellOccupied(cell3D))
                    Debug.Log($"[GridController] Cannot remove at cell {cell}, structure present");
                else
                    Debug.Log($"[GridController] Cannot remove at cell {cell}, already at floor (z=0)");
            }
        }

        protected override void SetActive(bool active)
        {
            base.SetActive(active);
            _cursor?.SetVisible(active);
        }
    }
}