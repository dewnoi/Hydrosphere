using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Controller
{
    // Middle-mouse drag pans, scroll wheel zooms.
    public class CameraController : MonoBehaviour
    {
        // Windows reports ~120 raw scroll units per physical wheel notch (WHEEL_DELTA).
        private const float k_ScrollUnitsPerNotch = 120f;

        [SerializeField] private Camera _camera;

        [SerializeField] private float _scrollSensitivity = 1f;
        [SerializeField] private float _minZoom = 2f;
        [SerializeField] private float _maxZoom = 15f;

        private bool _isDragging;
        private Vector3 _dragOrigin;

        private void Awake()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null) _camera = Camera.main;
        }

        private void Update()
        {
            if (Mouse.current == null || _camera == null) return;

            HandleDrag();
            HandleZoom();
        }

        private void HandleDrag()
        {
            if (Mouse.current.middleButton.wasPressedThisFrame)
            {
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
        }

        private void HandleZoom()
        {
            if (!_camera.orthographic) return;

            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Approximately(scroll, 0f)) return;

            Vector3 worldBefore = ScreenToWorld(Mouse.current.position.ReadValue());

            float notches = scroll / k_ScrollUnitsPerNotch;
            _camera.orthographicSize = Mathf.Clamp(
                _camera.orthographicSize - notches * _scrollSensitivity,
                _minZoom, _maxZoom);

            Vector3 worldAfter = ScreenToWorld(Mouse.current.position.ReadValue());
            _camera.transform.position += worldBefore - worldAfter;
        }

        private Vector3 ScreenToWorld(Vector2 screenPos)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_camera.transform.position.z));
            world.z = 0f;
            return world;
        }
    }
}
