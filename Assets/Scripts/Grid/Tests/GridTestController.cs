using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
/// Activated via GameModeManager (T key)
/// </summary>
public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private TileManager _tileManager;
    [SerializeField] private Sprite _demoSprite;
    [SerializeField] private WorldTestGenerator _worldTestGenerator;
    [SerializeField] private Vector2Int _generateAreaSize = new Vector2Int(10, 10);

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
            _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
            Debug.Log($"[TEST] Placed at cell {cell}, water={WaterManager.GetWaterAmount(cell3D, out float amount)}");
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (_gridManager.RemoveGrid(cell3D))
                Debug.Log($"[TEST] Removed at cell {cell}");
            else
                Debug.Log($"[TEST] Cannot remove at cell {cell}, structure present");
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            bool excavated = _tileManager.ExcavateColumn(cell);
            Debug.Log($"[TEST] Excavate at column {cell}: {(excavated ? "success" : "failed (already at min)")}");
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            bool elevated = _tileManager.ElevateColumn(cell, TerrainType.Loam);
            Debug.Log($"[TEST] Elevate at column {cell}: {(elevated ? "success" : "failed (already at max)")}");
        }
        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            _worldTestGenerator.GenerateStaircaseArea(cell, _generateAreaSize);
            Debug.Log($"[TEST] Generated staircase area at {cell}, size {_generateAreaSize}");
        }
    }

    private void SetActive(bool active)
    {
        _isActive = active;
        _previewRenderer.enabled = active;
    }
}