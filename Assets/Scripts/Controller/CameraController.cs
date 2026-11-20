using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;
using Hydrosphere.UI;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    // Middle-mouse drag pans, scroll wheel zooms.
    public class CameraController : MonoBehaviour
    {
        // Windows reports ~120 raw scroll units per physical wheel notch (WHEEL_DELTA).
        private const float k_ScrollUnitsPerNotch = 120f;

        [SerializeField] private Camera _camera;
        [SerializeField] private GridManager _gridManager;

        [SerializeField] private float _scrollSensitivity = 1f;
        [SerializeField] private float _minZoom = 2f;
        [SerializeField] private float _maxZoom = 15f;

        // allowed room to padding pass map.
        [SerializeField] private float _panPadding = 5f;

        private bool _isDragging;
        private Vector3 _dragOrigin;

        private bool _hasMapBounds;
        private Vector2 _mapWorldMin;
        private Vector2 _mapWorldMax;

        private void Awake()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null) _camera = Camera.main;
            if (_gridManager == null) _gridManager = FindFirstObjectByType<GridManager>();
        }

        private void Start()
        {
            ComputeMapBounds();
        }

        /*  Turn position back to World coordinate and calculate the min/max coordinate
         *  
         *  BUT in prototype scene the 0,0 which is the intial coordinate to compute bounding box of padding is not where it suppose to be in the scene
         *  it some how in the center-center-ish of the map, but the ComputeMapBounds expect it to be at the center-bottom,(As you can see in DrawGizmo in GridManager)
         *  this cause a problem where player can pan above more than under.
         *  
         *  Which i fix it by :
         *  find the real min/max of placed cells instead of assuming (0,0) is a center-bottom.
        */
        private void ComputeMapBounds()
        {
            if (_gridManager == null) return;

            bool isInitialize = false;
            int minCellX = 0, maxCellX = 0, minCellY = 0, maxCellY = 0;

            foreach (GridCell cell in _gridManager.GetAllCells())
            {
                Vector3Int pos = cell.Position;
                if (!isInitialize)
                {
                    minCellX = maxCellX = pos.x;
                    minCellY = maxCellY = pos.y;
                    isInitialize = true;
                    continue;
                }

                minCellX = Mathf.Min(minCellX, pos.x);
                maxCellX = Mathf.Max(maxCellX, pos.x);
                minCellY = Mathf.Min(minCellY, pos.y);
                maxCellY = Mathf.Max(maxCellY, pos.y);
            }

            if (!isInitialize) return;

            Vector3 corner00 = _gridManager.CellToWorld(new Vector2Int(minCellX, minCellY));
            Vector3 cornerX0 = _gridManager.CellToWorld(new Vector2Int(maxCellX, minCellY));
            Vector3 corner0Y = _gridManager.CellToWorld(new Vector2Int(minCellX, maxCellY));
            Vector3 cornerXY = _gridManager.CellToWorld(new Vector2Int(maxCellX, maxCellY));

            float minX = Mathf.Min(Mathf.Min(corner00.x, cornerX0.x), Mathf.Min(corner0Y.x, cornerXY.x)) - _panPadding;
            float maxX = Mathf.Max(Mathf.Max(corner00.x, cornerX0.x), Mathf.Max(corner0Y.x, cornerXY.x)) + _panPadding;
            float minY = Mathf.Min(Mathf.Min(corner00.y, cornerX0.y), Mathf.Min(corner0Y.y, cornerXY.y)) - _panPadding;
            float maxY = Mathf.Max(Mathf.Max(corner00.y, cornerX0.y), Mathf.Max(corner0Y.y, cornerXY.y)) + _panPadding;

            _mapWorldMin = new Vector2(minX, minY);
            _mapWorldMax = new Vector2(maxX, maxY);
            _hasMapBounds = true;
        }

        // call this everytime to capped the padding.
        private void ClampToMapBounds()
        {
            if (!_hasMapBounds) return;

            Vector3 pos = _camera.transform.position;
            pos.x = Mathf.Clamp(pos.x, _mapWorldMin.x, _mapWorldMax.x);
            pos.y = Mathf.Clamp(pos.y, _mapWorldMin.y, _mapWorldMax.y);
            _camera.transform.position = pos;
        }

        private void Update()
        {
            if (GameInput.IsBlocked) return;
            if (Mouse.current == null || _camera == null) return;

            HandleDrag();
            HandleZoom();
        }

        private void HandleDrag()
        {
            if (Mouse.current.middleButton.wasPressedThisFrame)
            {
                // A drag that starts on UI belongs to the UI.
                if (UIPointer.IsOverUI(Mouse.current.position.ReadValue())) return;

                _isDragging = true;
                // keep start point
                _dragOrigin = ScreenToWorld(Mouse.current.position.ReadValue());
            }
            else if (Mouse.current.middleButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }

            if (!_isDragging) return;
        
            // keep where the mouse move to and move the camera with the same vector
            Vector3 currentWorld = ScreenToWorld(Mouse.current.position.ReadValue());
            _camera.transform.position += _dragOrigin - currentWorld;

            // update start point
            _dragOrigin = ScreenToWorld(Mouse.current.position.ReadValue());

            ClampToMapBounds();
        }

        private void HandleZoom()
        {
            if (!_camera.orthographic) return;

            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Approximately(scroll, 0f)) return;

            // The wheel belongs to the UI (e.g. the build menu list) while the pointer is over it.
            if (UIPointer.IsOverUI(Mouse.current.position.ReadValue())) return;

            Vector3 worldBefore = ScreenToWorld(Mouse.current.position.ReadValue());

            float notches = scroll / k_ScrollUnitsPerNotch;
            _camera.orthographicSize = Mathf.Clamp(
                _camera.orthographicSize - notches * _scrollSensitivity,
                _minZoom, _maxZoom);

            Vector3 worldAfter = ScreenToWorld(Mouse.current.position.ReadValue());
            _camera.transform.position += worldBefore - worldAfter;

            ClampToMapBounds();
        }

        private Vector3 ScreenToWorld(Vector2 screenPos)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_camera.transform.position.z));
            world.z = 0f;
            return world;
        }
    }
}