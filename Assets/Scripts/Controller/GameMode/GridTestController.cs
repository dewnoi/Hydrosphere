using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
/// Activated via GameModeManager (T key)
/// </summary>
public class GridTestController : ModeController
{
    [SerializeField] private Vector2Int _testSize = new Vector2Int(1, 1);
    [SerializeField] private Sprite _demoSprite;

    public WaterManager WaterManager;
    private GameObject _previewObject;
    private SpriteRenderer _previewRenderer;

    public Sprite DemoSprite
    {
        get => _demoSprite;
        set => _demoSprite = value;
    }

    protected override GameMode ActiveMode => GameMode.GridTest;

    protected override void Start()
    {
        base.Start();

        _previewObject = new GameObject("GridPreview");
        _previewRenderer = _previewObject.AddComponent<SpriteRenderer>();
        _previewRenderer.sprite = _demoSprite;
        _previewRenderer.sortingLayerID = SortingLayers.PreviewObjectLayerId;
        _previewRenderer.enabled = _isActive;
    }

    private void Update()
    {
        if (!_isActive) return;
        if (Mouse.current == null) return;

        Vector2Int cell = GetMouseCell();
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
    }

    protected override void SetActive(bool active)
    {
        base.SetActive(active);
        _previewRenderer.enabled = active;
    }
}