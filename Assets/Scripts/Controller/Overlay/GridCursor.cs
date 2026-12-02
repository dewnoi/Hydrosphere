using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    /// <summary>
    /// Draws an isometric diamond outline around one cell's top face, used as the mouse cursor in grid tools.
    /// </summary>
    public class GridCursor
    {
        private const int k_CornerCount = 4;
        private const float k_HalfCell = 0.5f;
        private const string k_LineShaderName = "Sprites/Default";

        private readonly LineRenderer _outline;

        public GridCursor(string name, float lineWidth, Transform parent = null)
        {
            var cursorObject = new GameObject(name);
            if (parent != null) cursorObject.transform.SetParent(parent);
            _outline = cursorObject.AddComponent<LineRenderer>();
            _outline.loop = true;
            _outline.positionCount = k_CornerCount;
            _outline.useWorldSpace = true;
            _outline.widthMultiplier = lineWidth;
            _outline.material = new Material(Shader.Find(k_LineShaderName));
            _outline.sortingLayerID = SortingLayers.PreviewObjectLayerId;
            _outline.enabled = false;
        }

        public void SetVisible(bool visible) => _outline.enabled = visible;

        // For cursors made for a while, like dig order markers
        public void Destroy()
        {
            if (_outline != null) Object.Destroy(_outline.gameObject);
        }

        // center is the middle of the cell's top face; cellSize comes from the Unity Grid.
        public void Show(Vector3 center, Vector3 cellSize, Color color)
        {
            float halfX = cellSize.x * k_HalfCell;
            float halfY = cellSize.y * k_HalfCell;

            _outline.SetPosition(0, center + new Vector3(0f, halfY));
            _outline.SetPosition(1, center + new Vector3(halfX, 0f));
            _outline.SetPosition(2, center + new Vector3(0f, -halfY));
            _outline.SetPosition(3, center + new Vector3(-halfX, 0f));
            _outline.startColor = _outline.endColor = color;
        }

        // Outlines side block. 
        public void ShowFace(Vector3 center, Vector3 cellSize, CellFace face, Color color)
        {
            float halfX = cellSize.x * k_HalfCell;
            float halfY = cellSize.y * k_HalfCell;
            float offSetSide = face == CellFace.X ? -halfX : halfX;

            _outline.SetPosition(0, center + new Vector3(0f, -halfY));
            _outline.SetPosition(1, center + new Vector3(offSetSide, 0f));
            _outline.SetPosition(2, center + new Vector3(offSetSide, 0f) + new Vector3(0f, -cellSize.y));
            _outline.SetPosition(3, center + new Vector3(0f, -halfY) + new Vector3(0f, -cellSize.y));
            _outline.startColor = _outline.endColor = color;
        }
    }
}