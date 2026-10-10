using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Controller
{
    /// <summary>
    /// Terrain editing in Grid mode (T key): left click adds a block on top of the column under the mouse,
    /// right click removes the top block. The cursor is green when a block can be added there.
    /// </summary>
    public class GridController : ModeController
    {
        private const string k_CursorObjectName = "GridCursor";

        [SerializeField] private TerrainType _elevateTerrain = TerrainType.Loam;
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

            Vector2Int column = GetMouseCell();
            bool canElevate = _gridManager.CanElevateColumn(column);

            _cursor.Show(_gridManager.CellToWorld(column), _gridManager.CellSize, canElevate ? Color.green : Color.red);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                _gridManager.ElevateColumn(column, _elevateTerrain);

            if (Mouse.current.rightButton.wasPressedThisFrame)
                _gridManager.ExcavateColumn(column);
        }

        protected override void SetActive(bool active)
        {
            base.SetActive(active);
            _cursor?.SetVisible(active);
        }
    }
}
