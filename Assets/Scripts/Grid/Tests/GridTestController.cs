using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using UnityEngine;
using UnityEngine.InputSystem;

public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private TileManager _tileManager;
    [SerializeField] private Sprite _demoSprite; // Kept for other callers; no longer used as the cursor
    [SerializeField] private WorldTestGenerator _worldTestGenerator;
    [SerializeField] private Vector2Int _generateAreaSize = new Vector2Int(10, 10);

    [Header("Cursor")]
    [SerializeField] private Vector3 _cursorOffset = Vector3.zero; // Tune so the outline sits on the block's top face
    [SerializeField] private float _cursorWidth = 0.03f;

    public WaterManager WaterManager;

    private LineRenderer _cursorOutline;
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
        CreateCursorOutline();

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
        int surfaceHeight = _tileManager.GetSurfaceHeight(cell);
        bool isEmptyColumn = surfaceHeight < 0;

        // Empty column: cursor and placement sit on the floor (z=0), never z=-1
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, Mathf.Max(0, surfaceHeight));

        // Left click creates new ground on an empty column only; use R to stack on existing ground
        bool canPlace = isEmptyColumn && !_gridManager.IsCellBlocked(cell3D);
        UpdateCursorOutline(_gridManager.CellToWorld(cell3D), canPlace ? Color.green : Color.red);

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
            _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
            Debug.Log($"[TEST] Placed at cell {cell}, water={WaterManager.GetWaterAmount(cell3D, out float amount)}");
        }

        // Right click follows the same rule as E: removes the top block, never the z=0 floor
        if (Mouse.current.rightButton.wasPressedThisFrame && !isEmptyColumn)
        {
            if (_gridManager.RemoveGrid(cell3D))
                Debug.Log($"[TEST] Removed top block at cell {cell}");
            else if (_gridManager.IsCellOccupied(cell3D))
                Debug.Log($"[TEST] Cannot remove at cell {cell}, structure present");
            else
                Debug.Log($"[TEST] Cannot remove at cell {cell}, already at floor (z=0)");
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

        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            _worldTestGenerator.GeneratePerlinArea(cell, _generateAreaSize);
            Debug.Log($"[TEST] Generated Perlin area at {cell}, size {_generateAreaSize}");
        }
    }

    private void CreateCursorOutline()
    {
        var go = new GameObject("GridCursor");
        _cursorOutline = go.AddComponent<LineRenderer>();
        _cursorOutline.loop = true;
        _cursorOutline.positionCount = 4;
        _cursorOutline.useWorldSpace = true;
        _cursorOutline.widthMultiplier = _cursorWidth;
        _cursorOutline.material = new Material(Shader.Find("Sprites/Default"));
        _cursorOutline.sortingLayerID = SortingLayers.PreviewObjectLayerId;
        _cursorOutline.enabled = _isActive;
    }

    // Draws an isometric diamond the size of one cell around the given center.
    private void UpdateCursorOutline(Vector3 center, Color color)
    {
        Vector3 c = center + _cursorOffset;
        float hx = _gridManager.CellSize.x * 0.5f;
        float hy = _gridManager.CellSize.y * 0.5f;

        _cursorOutline.widthMultiplier = _cursorWidth;
        _cursorOutline.SetPosition(0, c + new Vector3(0f, hy));
        _cursorOutline.SetPosition(1, c + new Vector3(hx, 0f));
        _cursorOutline.SetPosition(2, c + new Vector3(0f, -hy));
        _cursorOutline.SetPosition(3, c + new Vector3(-hx, 0f));
        _cursorOutline.startColor = _cursorOutline.endColor = color;
    }

    private void SetActive(bool active)
    {
        _isActive = active;
        if (_cursorOutline != null) _cursorOutline.enabled = active;
    }
}