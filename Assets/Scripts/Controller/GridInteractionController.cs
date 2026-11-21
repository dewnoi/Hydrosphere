using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Controller
{
    /* Base class for controller that needs GridManager and mouse to cell but DO NOT be inside GameModeManager.
     * e.g. InspectController
     */
    public abstract class GridInteractionController : MonoBehaviour
    {
        [SerializeField] protected GridManager _gridManager;
        [SerializeField] protected Camera _camera;

        protected virtual void Awake()
        {
            if (_gridManager == null) _gridManager = FindFirstObjectByType<GridManager>();
            if (_camera == null) _camera = Camera.main;
        }

        // Mouse position on grid.
        protected Vector2Int GetMouseCell() => GetMouseHit().Column;

        // Mouse position on grid
        protected CellHit GetMouseHit()
        {
            Vector2 screenPosition = Mouse.current.position.ReadValue();

            Vector3 worldPosition = _camera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z)
            );
            worldPosition.z = 0f;

            return _gridManager.Pick(worldPosition);
        }
    }
}