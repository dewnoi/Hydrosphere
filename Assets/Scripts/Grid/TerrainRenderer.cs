using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Tilemaps;

public class TerrainRenderer : MonoBehaviour
{
    [SerializeField] private TileManager _tileManager;
    [SerializeField] private Tilemap _tilemap;

    // Renders one column: draws every block from z=0 up to its surface height.
    public void RenderColumn(Vector2Int column)
    {
        int height = _tileManager.GetSurfaceHeight(column);

        if (height < 0)
        {
            ClearColumnFrom(column, 0);
            return;
        }

        for (int z = 0; z <= height; z++)
        {
            Vector3Int displayPos = new Vector3Int(column.x, column.y, z);
            TerrainType? terrain = _tileManager.GetTerrainAt(displayPos);
            if (!terrain.HasValue) continue;

            bool useSurface = z == height && _tileManager.IsSurfaceTile(displayPos);
            _tilemap.SetTile(displayPos, _tileManager.GetTerrainTile(terrain.Value, useSurface));
        }

        ClearColumnFrom(column, height + 1);
    }

    // Removes any leftover tiles above the given z — needed when a column shrinks (excavate).
    private void ClearColumnFrom(Vector2Int column, int fromZ)
    {
        for (int z = fromZ; z <= _tileManager.MaxElevation; z++)
        {
            _tilemap.SetTile(new Vector3Int(column.x, column.y, z), null);
        }
    }

    // Renders every column that currently has at least one grid tile.
    public void RenderAll()
    {
        foreach (Vector2Int column in _tileManager.GetAllGridColumns())
        {
            RenderColumn(column);
        }
    }

    private void Start() => RenderAll();
}