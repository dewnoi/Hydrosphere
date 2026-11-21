using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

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

        [SerializeField] private TerrainType _placeTerrain = TerrainType.Loam;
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
            if (GameInput.IsBlocked) return;
            if (Mouse.current == null) return;

            CellHit hit = GetMouseHit();
            Vector2Int placeColumn = hit.PlaceColumn;
            Color color = _gridManager.CanPlaceBlock(placeColumn) ? Color.green : Color.red;

            if (hit.IsSide)
            {
                _gridManager.GetFaceCorners(hit, out Vector3 topA, out Vector3 topB, out Vector3 bottomB, out Vector3 bottomA);
                _cursor.ShowFace(topA, topB, bottomB, bottomA, color);
            }
            else
                _cursor.Show(_gridManager.CellToWorld(hit.Column), _gridManager.CellSize, color);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                _gridManager.PlaceBlock(placeColumn, _placeTerrain);

            if (Mouse.current.rightButton.wasPressedThisFrame)
                _gridManager.RemoveBlock(hit.Column);
        }

        protected override void SetActive(bool active)
        {
            base.SetActive(active);
            _cursor?.SetVisible(active);
        }
    }
}