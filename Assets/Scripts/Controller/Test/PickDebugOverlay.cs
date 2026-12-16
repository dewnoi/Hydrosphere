using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Controller
{
    // Shows what the mouse picking returns.
    public class PickDebugOverlay : MonoBehaviour
    {
        [SerializeField] private GridManager _gridManager;
        [SerializeField] private Camera _camera;

        private void Awake()
        {
            if (_gridManager == null) _gridManager = FindFirstObjectByType<GridManager>();
            if (_camera == null) _camera = Camera.main;
        }

        private void OnGUI()
        {
            if (_gridManager == null || _camera == null || Mouse.current == null) return;

            Vector2 screen = Mouse.current.position.ReadValue();
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            world.z = 0f;

            Vector2Int picked = _gridManager.WorldToCell(world);
            var heights = _gridManager.GetColumnHeights(picked);

            string text = $"world {world.x:F2}, {world.y:F2}\n" +
                          $"picked {picked}  ground {heights.Ground}  top {heights.Top}\n" +
                          $"cursor at {_gridManager.CellToWorld(picked)}\n";

            for (int h = 1; h >= -1; h--)
            {
                Vector2Int column = _gridManager.WorldToCellAtHeight(world, h);
                text += $"level {h}: column {column}  ground {_gridManager.GetGroundHeight(column)}\n";
            }

            GUI.Label(new Rect(910, 570, 600, 140), text);
        }
    }
}