using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    [SerializeField] private float tileWidth = 64f;
    [SerializeField] private float tileHeight = 32f;
    [SerializeField] private int mapSizeX = 20;
    [SerializeField] private int mapSizeY = 20;

    private readonly Dictionary<Vector3Int, GridCell> cells = new Dictionary<Vector3Int, GridCell>();
    private readonly HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>();

    private void InitializeGrid(){
        for (int x = 0; x < mapSizeX; x++)
            for (int y = 0; y < mapSizeY; y++){
                var pos = new Vector3Int(x, y, 0);
                cells[pos] = new GridCell(pos, TerrainType.Loam); // Temporary default terrain until biome generation from the weather system is ready
            }
    }

    private void Awake(){
        InitializeGrid();
    }

    public bool TryGetCell(Vector3Int pos, out GridCell cell) 
        => cells.TryGetValue(pos, out cell);

    public bool CanPlace(Vector2Int origin, Vector2Int size){
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++){
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                if (!cells.ContainsKey(pos) || occupiedCells.Contains(pos))
                    return false;
            }
        return true;
    }

    public void Place(Vector2Int origin, Vector2Int size){
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++){
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                occupiedCells.Add(pos);
            }
    }

    public void Remove(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                var pos = new Vector3Int(origin.x + x, origin.y + y, 0);
                occupiedCells.Remove(pos);
            }
    }

    //Screen to Grid (isometric)
    public Vector2Int WorldToCell(Vector3 worldPosition){
        int gx = Mathf.FloorToInt(worldPosition.x / tileWidth + worldPosition.y / tileHeight);
        int gy = Mathf.FloorToInt(worldPosition.y / tileHeight - worldPosition.x / tileWidth);
        return new Vector2Int(gx, gy);
    }

    //Grid to Screen (isometric)
    public Vector3 CellToWorld(Vector2Int cell){
        float halfW = tileWidth / 2f;
        float halfH = tileHeight / 2f;
        float screenX = (cell.x - cell.y) * halfW;
        float screenY = (cell.x + cell.y) * halfH;
        return new Vector3(screenX, screenY, 0f);
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        Vector3 corner00 = CellToWorld(new Vector2Int(0, 0));
        Vector3 cornerX0 = CellToWorld(new Vector2Int(mapSizeX, 0));
        Vector3 corner0Y = CellToWorld(new Vector2Int(0, mapSizeY));
        Vector3 cornerXY = CellToWorld(new Vector2Int(mapSizeX, mapSizeY));

        Gizmos.DrawLine(corner00, cornerX0);
        Gizmos.DrawLine(cornerX0, cornerXY);
        Gizmos.DrawLine(cornerXY, corner0Y);
        Gizmos.DrawLine(corner0Y, corner00);
    }
}
