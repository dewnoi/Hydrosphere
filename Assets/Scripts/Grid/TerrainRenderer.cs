using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Renders terrain data from GridManager onto the Tilemap.
/// Keeps terrain data and visual representation separated.
/// </summary>
public class TerrainRenderer : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private TileBase clayTile;
    [SerializeField] private TileBase loamTile;
    [SerializeField] private TileBase sandyTile;
    [SerializeField] private TileBase waterTile;
    [SerializeField] private TileBase concreteTile;

    /// <summary>
    /// Renders a single cell based on its terrain type.
    /// Can be called when terrain changes at runtime.
    /// </summary>
    public void RenderCell(Vector3Int position, TerrainType terrain)
    {
        TileBase tile = terrain switch
        {
            TerrainType.Clay => clayTile,
            TerrainType.Loam => loamTile,
            TerrainType.Sandy => sandyTile,
            TerrainType.Water => waterTile,
            TerrainType.Concrete => concreteTile,
            _ => null
        };
        tilemap.SetTile(position, tile);
    }

    /// <summary>
    /// Renders all cells using their current terrain data.
    /// </summary>
    public void RenderAll()
    {
        foreach (GridCell cell in gridManager.GetAllCells())
        {
            RenderCell(cell.Position, cell.Terrain);
        }
    }

    private void Start()
    {
        RenderAll();
    }
}
