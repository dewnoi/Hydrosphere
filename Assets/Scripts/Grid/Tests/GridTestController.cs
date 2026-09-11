using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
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
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2Int cell = _gridManager.WorldToCell(mouseWorldPos);
        Vector3 snappedWorldPos = _gridManager.CellToWorld(cell);
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, 0);

        _previewObject.transform.position = snappedWorldPos;

        bool canPlace = !_gridManager.IsAvailableCell(cell3D);
        _previewRenderer.color = canPlace ? Color.green : Color.red;

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
            // _gridManager.PlaceGrid(cell3D, TerrainType.Loam);
            // Debug.Log($"[TEST] Placed at cell {cell}");
            WaterManager.GetWaterAmount(cell3D, out float waterAmount);
            Debug.Log($"{cell3D} {waterAmount}");

        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            _gridManager.RemoveGrid(cell3D);
            Debug.Log($"[TEST] Removed at cell {cell}");
        }
    }
}