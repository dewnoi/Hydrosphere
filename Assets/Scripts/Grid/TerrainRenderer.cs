using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Renders terrain data from GridManager onto the Tilemap.
/// Keeps terrain data and visuals separated.
/// </summary>
public class TerrainRenderer : MonoBehaviour
{
    /// <summary>World-unit Y offset applied per elevation level away from surface.</summary>
    private const float HEIGHT_OFFSET_PER_LEVEL = 0.1f;

    [SerializeField] private GridManager _gridManager;
    [SerializeField] private Tilemap _tilemap;
    [SerializeField] private TileBase _clayTile;
    [SerializeField] private TileBase _loamTile;
    [SerializeField] private TileBase _sandyTile;
    [SerializeField] private TileBase _waterTile;
    [SerializeField] private TileBase _concreteTile;
    [SerializeField] private TileBase _excavatedTile;
    [SerializeField] private Tilemap _undergroundTilemap;
    [SerializeField] private TileBase _undergroundTile;

    /// <summary>Renders one cell: excavated tile if dug below surface, else normal terrain tile.</summary>
    public void RenderCell(Vector3Int position, TerrainType terrain, int elevationLevel)
    {
        bool isExcavated = elevationLevel < GridCell.SURFACE_ELEVATION;
        TileBase tile = isExcavated ? _excavatedTile : GetSurfaceTile(terrain);
        _tilemap.SetTile(position, tile);

        _undergroundTilemap.SetTile(position, isExcavated ? _undergroundTile : null);

        float heightOffset = (elevationLevel - GridCell.SURFACE_ELEVATION) * HEIGHT_OFFSET_PER_LEVEL;
        _tilemap.SetTransformMatrix(position, Matrix4x4.Translate(new Vector3(0f, heightOffset, 0f)));
    }

    /// <summary>Maps terrain type to its normal (unexcavated) tile asset.</summary>
    private TileBase GetSurfaceTile(TerrainType terrain) => terrain switch
    {
        TerrainType.Clay => _clayTile,
        TerrainType.Loam => _loamTile,
        TerrainType.Sandy => _sandyTile,
        TerrainType.Water => _waterTile,
        TerrainType.Concrete => _concreteTile,
        _ => null
    };

    /// <summary>Renders all cells from current terrain data.</summary>
    public void RenderAll()
    {
        foreach (GridCell cell in _gridManager.GetAllCells())
        {
            RenderCell(cell.Position, cell.Terrain, cell.ElevationLevel);
        }
    }

    private void Start() => RenderAll();
}