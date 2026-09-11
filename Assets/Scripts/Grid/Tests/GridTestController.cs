using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
/// Activated via GameModeManager (T key)
/// </summary>
public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private Vector2Int _testSize = new Vector2Int(1, 1);
    [SerializeField] private Sprite _demoSprite;

    public WaterManager WaterManager;
    private GameObject _previewObject;
    private SpriteRenderer _previewRenderer;
    private Camera _mainCamera;
    private bool _isActive = false;

    public Sprite DemoSprite
    {
        get => _demoSprite;
        set => _demoSprite = value;
    }

    private void Awake()
    {
        _mainCamera = Camera.main;
    }

    private void Start()
    {
        _previewObject = new GameObject("GridPreview");
        _previewRenderer = _previewObject.AddComponent<SpriteRenderer>();
        _previewRenderer.sprite = _demoSprite;
        _previewRenderer.sortingLayerID = SortingLayers.PreviewObjectLayerId;
        _previewRenderer.enabled = _isActive;

        // subscribe
        if (GameModeManager.Instance != null)
            GameModeManager.Instance.ModeChanged += OnGameModeChanged;
    }

    private void OnDestroy()
    {
        // unsubscribe
        if (GameModeManager.Instance != null)
            GameModeManager.Instance.ModeChanged -= OnGameModeChanged;
    }

    private void OnGameModeChanged(GameMode mode) => SetActive(mode == GameMode.GridTest);

    private void Update()
    {
        if (!_isActive) return;
        if (Mouse.current == null) return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2Int cell = _gridManager.WorldToCell(mouseWorldPos);
        Vector3 snappedWorldPos = _gridManager.CellToWorld(cell);
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, 0);

        _previewObject.transform.position = snappedWorldPos;

        bool canPlace = !_gridManager.IsCellBlocked(cell3D);
        _previewRenderer.color = canPlace ? Color.green : Color.red;

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
<<<<<<< HEAD
            _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
            Debug.Log($"[TEST] Placed at cell {cell}, water={WaterManager.GetWaterAmount(cell3D)}");
=======
            // _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
            // Debug.Log($"[TEST] Placed at cell {cell}");
            WaterManager.GetWaterAmount(cell3D, out float waterAmount);
            Debug.Log($"{cell3D} {waterAmount}");

>>>>>>> a74a724 (kickback: correct water flow logic error)
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (_gridManager.RemoveGrid(cell3D))
                Debug.Log($"[TEST] Removed at cell {cell}");
            else
                Debug.Log($"[TEST] Cannot remove at cell {cell}, structure present");
        }
    }

    private void SetActive(bool active)
    {
        _isActive = active;
        _previewRenderer.enabled = active;
    }
}