using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Controller
{
    /*  just a stub for dev to see how the grid align ( toggle by pressing G )
     */
    [DefaultExecutionOrder(-1000)]
    public class GridDebugRenderer : MonoBehaviour
    {
        [SerializeField] private GridManager _gridManager;
        [SerializeField] private Color _gridColor = new Color(1f, 1f, 0f, 0.35f);
        [SerializeField] private bool _showGrid = true;
        [SerializeField] private int _cellPadding = 2;
        [SerializeField] private float _lineWidth = 2f;

        private static Texture2D _lineTexture;

        private static Texture2D LineTexture
        {
            get
            {
                if (_lineTexture == null)
                {
                    _lineTexture = new Texture2D(1, 1);
                    _lineTexture.SetPixel(0, 0, Color.white);
                    _lineTexture.Apply();
                    _lineTexture.hideFlags = HideFlags.HideAndDontSave;
                }
                return _lineTexture;
            }
        }

        private void Update()
        {
            if (GameInput.IsBlocked) return;
            if (Keyboard.current != null && Keyboard.current[Keybinds.ToggleGridOverlay].wasPressedThisFrame)
                _showGrid = !_showGrid;
        }

        private void OnGUI()
        {
            if (!_showGrid || _gridManager == null || GameInput.IsBlocked) return;

            Camera camera = Camera.main;
            if (camera == null) return;

            Grid grid = _gridManager.UnityGrid;
            if (grid == null) return;

            if (!TryGetVisibleCellRange(camera, out int minX, out int maxX, out int minY, out int maxY))
                return;

            for (int x = minX; x <= maxX; x++)
                DrawWorldLine(camera, grid.CellToWorld(new Vector3Int(x, minY, 0)), grid.CellToWorld(new Vector3Int(x, maxY, 0)));

            for (int y = minY; y <= maxY; y++)
                DrawWorldLine(camera, grid.CellToWorld(new Vector3Int(minX, y, 0)), grid.CellToWorld(new Vector3Int(maxX, y, 0)));
        }

        private bool TryGetVisibleCellRange(Camera camera, out int minX, out int maxX, out int minY, out int maxY)
        {
            minX = maxX = minY = maxY = 0;

            Vector3 forward = camera.transform.forward;
            if (Mathf.Approximately(forward.z, 0f)) return false;
            float distance = -camera.transform.position.z / forward.z;
            if (distance <= 0f) return false;

            Vector3 bottomLeft  = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
            Vector3 bottomRight = camera.ViewportToWorldPoint(new Vector3(1f, 0f, distance));
            Vector3 topLeft     = camera.ViewportToWorldPoint(new Vector3(0f, 1f, distance));
            Vector3 topRight    = camera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));

            Vector2Int c0 = _gridManager.WorldToCell(bottomLeft);
            Vector2Int c1 = _gridManager.WorldToCell(bottomRight);
            Vector2Int c2 = _gridManager.WorldToCell(topLeft);
            Vector2Int c3 = _gridManager.WorldToCell(topRight);

            minX = Mathf.Min(Mathf.Min(c0.x, c1.x), Mathf.Min(c2.x, c3.x)) - _cellPadding;
            maxX = Mathf.Max(Mathf.Max(c0.x, c1.x), Mathf.Max(c2.x, c3.x)) + _cellPadding;
            minY = Mathf.Min(Mathf.Min(c0.y, c1.y), Mathf.Min(c2.y, c3.y)) - _cellPadding;
            maxY = Mathf.Max(Mathf.Max(c0.y, c1.y), Mathf.Max(c2.y, c3.y)) + _cellPadding;

            return true;
        }

        private void DrawWorldLine(Camera camera, Vector3 worldA, Vector3 worldB)
        {
            Vector3 screenA = camera.WorldToScreenPoint(worldA);
            Vector3 screenB = camera.WorldToScreenPoint(worldB);
            if (screenA.z < 0f || screenB.z < 0f) return;

            Vector2 a = new Vector2(screenA.x, Screen.height - screenA.y);
            Vector2 b = new Vector2(screenB.x, Screen.height - screenB.y);

            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.001f) return;

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            Color previousColor = GUI.color;
            Matrix4x4 previousMatrix = GUI.matrix;

            GUI.color = _gridColor;
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.DrawTexture(new Rect(a.x, a.y - _lineWidth * 0.5f, length, _lineWidth), LineTexture);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }
}
