using UnityEngine;
using UnityEngine.InputSystem;

public class GridTestController : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Vector2Int testSize = new Vector2Int(1, 1);

    private GameObject previewObject;
    private SpriteRenderer previewRenderer;

    private void Start()
    {
        previewObject = new GameObject("GridPreview");
        Destroy(previewObject.GetComponent<Collider>());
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
            gridManager.Place(cell, testSize);
            Debug.Log($"[TEST] Placed at cell {cell}");
        }
    }

    private Sprite CreateWhiteSquareSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
    }

    private void OnGUI()
    {
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2Int cell = gridManager.WorldToCell(mouseWorldPos);
        Vector3Int cell3D = new Vector3Int(cell.x, cell.y, 0);

        string info;
        if (gridManager.TryGetCell(cell3D, out GridCell gridCell))
        {
            info = $"Cell: {cell}\nTerrain: {gridCell.Terrain}\nWater: {gridCell.WaterAmount}";
        }
        else
        {
            info = $"Cell: {cell}\n(นอกขอบเขตแมป)";
        }

        float guiY = Screen.height - mouseScreenPos.y;
        GUI.Box(new Rect(mouseScreenPos.x + 15, guiY - 15, 160, 60), info);
    }
}