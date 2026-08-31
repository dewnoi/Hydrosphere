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
        previewRenderer.sprite = CreateWhiteSquareSprite();
        previewObject.transform.localScale = new Vector3(0.9f, 0.45f, 1f);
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
            renderer.sprite = CreateWhiteSquareSprite();
            renderer.color = Color.blue;
            renderer.sortingOrder = 1;
            placed.transform.position = snappedWorldPos;
            placed.transform.localScale = new Vector3(0.9f, 0.45f, 1f);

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

    private Sprite CreateWhiteSquareSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(
            tex,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1
        );
    }
}