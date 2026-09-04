using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Test controller for verifying GridManager placement, removal, and isometric coordinate conversion.
/// </summary>
public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Vector2Int testSize = new Vector2Int(1, 1);

    private GameObject previewObject;
    private SpriteRenderer previewRenderer;

    private void Start()
    {
        previewObject = new GameObject("GridPreview");
        previewRenderer = previewObject.AddComponent<SpriteRenderer>();
        previewRenderer.sprite = CreateDiamondSprite();
        previewObject.transform.localScale = gridManager.CellSize;
        previewRenderer.sortingOrder = 1;
    }

    private void Update()
    {
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2Int cell = gridManager.WorldToCell(mouseWorldPos);
        Vector3 snappedWorldPos = gridManager.CellToWorld(cell);

        previewObject.transform.position = snappedWorldPos;

        bool canPlace = gridManager.CanPlace(cell, testSize);
        previewRenderer.color = canPlace ? Color.green : Color.red;

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
            // Create a separate object to verify the Place and Remove functionality.
            GameObject placed = new GameObject($"Placed_{cell}");
            var renderer = placed.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateDiamondSprite();
            renderer.color = Color.blue;
            renderer.sortingOrder = 1;
            placed.transform.position = snappedWorldPos;
            placed.transform.localScale = gridManager.CellSize;

            gridManager.Place(cell, testSize, placed);
            Debug.Log($"[TEST] Placed at cell {cell}");
        }

        // Right click to test Remove.
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            gridManager.Remove(cell, testSize);
            Debug.Log($"[TEST] Removed at cell {cell}");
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

        float pixelsPerUnit = width / gridManager.CellSize.x;
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }
}