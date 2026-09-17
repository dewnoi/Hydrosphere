using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Tilemaps;

/// <summary>
/// Renders terrain data from TileManager onto the Tilemap.
/// Z-axis model: renders only the topmost grid tile per column.
/// </summary>
public class TerrainRenderer : MonoBehaviour
{
    /// <summary>World-unit Y offset applied per Z level, so higher columns visibly sit higher.</summary>
    private const float k_HeightOffsetPerLevel = 0.1f;

    [SerializeField] private TileManager _tileManager;
    
    [SerializeField] private Tilemap _tilemap;
    [SerializeField] private TileBase _clayTile;
    [SerializeField] private TileBase _loamTile;
    [SerializeField] private TileBase _sandyTile;
    [SerializeField] private TileBase _concreteTile;

    /// <summary>Renders one column: finds its topmost block and draws that block's terrain.</summary>
    public void RenderColumn(Vector2Int column)
    {
        int height = _tileManager.GetSurfaceHeight(column);
        Vector3Int displayPos = new Vector3Int(column.x, column.y, 0);

        if (height < 0)
        {
            _tilemap.SetTile(displayPos, null);
            return;
        }

        TerrainType? terrain = _tileManager.GetTerrainAt(new Vector3Int(column.x, column.y, height));
        _tilemap.SetTile(displayPos, terrain.HasValue ? GetSurfaceTile(terrain.Value) : null);

        float heightOffset = height * k_HeightOffsetPerLevel;
        _tilemap.SetTransformMatrix(displayPos, Matrix4x4.Translate(new Vector3(0f, heightOffset, 0f)));
    }

    private TileBase GetSurfaceTile(TerrainType terrain) => terrain switch
    {
        TerrainType.Clay => _clayTile,
        TerrainType.Loam => _loamTile,
        TerrainType.Sandy => _sandyTile,
        TerrainType.Concrete => _concreteTile,
        _ => null
    };

    /// <summary>Renders every column that currently has at least one grid tile.</summary>
    public void RenderAll()
    {
        foreach (Vector2Int column in _tileManager.GetAllGridColumns())
        {
            RenderColumn(column);
        }
    }

    private void Start() => RenderAll();
}