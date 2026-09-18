using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Controller
{
    /* Base class for controller that needs GridManager and mouse to cell but DO NOT be inside GameModeManager.
     * e.g. InspectController
     */
    public abstract class GridInteractionController : MonoBehaviour
    {
        [SerializeField] protected GridManager _gridManager;

        protected virtual void Awake()
        {
            if (_gridManager == null) _gridManager = FindFirstObjectByType<GridManager>();
        }

        // Mouse position on grid.
        protected Vector2Int GetMouseCell()
        {
            Vector2 screenPosition = Mouse.current.position.ReadValue();

            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -Camera.main.transform.position.z)
            );
            worldPosition.z = 0f;

            return _gridManager.WorldToCell(worldPosition);
        }
    }
}
