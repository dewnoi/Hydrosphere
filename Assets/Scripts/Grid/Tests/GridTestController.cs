using Hydrosphere.Tilemaps;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
/// </summary>
public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private Vector2Int _testSize = new Vector2Int(1, 1);
    [SerializeField] private TileManager _tileManager;

    private GameObject _previewObject;
    private SpriteRenderer _previewRenderer;

    private void Start()
    {
        _previewObject = new GameObject("GridPreview");
        _previewRenderer = _previewObject.AddComponent<SpriteRenderer>();
        _previewRenderer.sprite = CreateDiamondSprite();
        _previewObject.transform.localScale = _gridManager.CellSize;
    }

    private void Update()
    {
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2Int cell = _gridManager.WorldToCell(mouseWorldPos);
        Vector3 snappedWorldPos = _gridManager.CellToWorld(cell);

        _previewObject.transform.position = snappedWorldPos;

        bool canPlace = _gridManager.CanPlace(cell, _testSize);
        _previewRenderer.color = canPlace ? Color.green : Color.red;

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
            // Create a separate object to verify the Place and Remove functionality.
            GameObject placed = new GameObject($"Placed_{cell}");
            var renderer = placed.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateDiamondSprite();
            renderer.color = Color.blue;
            renderer.sortingOrder = 1;
            placed.transform.position = snappedWorldPos;
            placed.transform.localScale = _gridManager.CellSize;

            _gridManager.Place(cell, _testSize, placed);
        }

        // Right click to test Remove.
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            _gridManager.Remove(cell, _testSize);
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Vector3Int cellPos = new Vector3Int(cell.x, cell.y, 0);
            _gridManager.ExcavateCell(cellPos);
        }
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Vector3Int cellPos = new Vector3Int(cell.x, cell.y, 0);
            _gridManager.ExcavateCell(cellPos);
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _tileManager.ElevateColumn(cell, TerrainType.Loam);
        }
    }

    private Sprite CreateDiamondSprite()
    {
        int width = 32;
        int height = 32;
        Texture2D tex = new Texture2D(width, height);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x + 0.5f) / width * 2f - 1f;   // -1 ถึง 1
                float ny = (y + 0.5f) / height * 2f - 1f;  // -1 ถึง 1
                bool insideDiamond = Mathf.Abs(nx) + Mathf.Abs(ny) <= 1f;
                tex.SetPixel(x, y, insideDiamond ? Color.white : new Color(0, 0, 0, 0));
            }
        }
        tex.Apply();

        float pixelsPerUnit = width / _gridManager.CellSize.x;
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }
}