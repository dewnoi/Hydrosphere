using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Controller
{
    /// <summary>
    /// Terrain editing in Grid mode (T key): left click places a block on top of the column under the mouse,
    /// right click removes the top block. The cursor is green when a block can be placed there.
    /// </summary>
    public class GridController : ModeController
    {
        private const string k_CursorObjectName = "GridCursor";

        [SerializeField, FormerlySerializedAs("_elevateTerrain")] private TerrainType _placeTerrain = TerrainType.Loam;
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
            bool canPlace = _gridManager.CanPlaceBlock(column);

            _cursor.Show(_gridManager.CellToWorld(column), _gridManager.CellSize, canPlace ? Color.green : Color.red);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                _gridManager.PlaceBlock(column, _placeTerrain);

            if (Mouse.current.rightButton.wasPressedThisFrame)
                _gridManager.RemoveBlock(column);
        }

        protected override void SetActive(bool active)
        {
            base.SetActive(active);
            _cursor?.SetVisible(active);
        }
    }
}
