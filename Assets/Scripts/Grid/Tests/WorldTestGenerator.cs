using UnityEngine;
using Hydrosphere.Tilemaps;

/// <summary>
/// Test-only tool: fills a rectangular area with varied elevation so water
/// flow has terrain to react to. Not a real world-gen system — just calls
/// the existing ElevateColumn API repeatedly per column.
/// </summary>
public class WorldTestGenerator : MonoBehaviour
{
    [SerializeField] private TileManager _tileManager;
    [SerializeField] private TerrainType _terrain = TerrainType.Loam;
    [SerializeField] private int _minHeight = 0;
    [SerializeField] private int _maxHeight = 5;

    /// <summary>Random height per column — good for messy, unpredictable terrain.</summary>
    public void GenerateRandomArea(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int column = new Vector2Int(origin.x + x, origin.y + y);
                int targetHeight = Random.Range(_minHeight, _maxHeight + 1);
                BuildColumnTo(column, targetHeight);
            }
        }
    }

    /// <summary>Height increases linearly along X — good for a clean visual staircase.</summary>
    public void GenerateStaircaseArea(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
        {
            int targetHeight = Mathf.Clamp(x, _minHeight, _maxHeight);
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int column = new Vector2Int(origin.x + x, origin.y + y);
                BuildColumnTo(column, targetHeight);
            }
        }
    }

    private void BuildColumnTo(Vector2Int column, int targetHeight)
    {
        int currentHeight = _tileManager.GetSurfaceHeight(column);
        while (currentHeight < targetHeight)
        {
            if (!_tileManager.ElevateColumn(column, _terrain)) break; // hit k_MaxElevation
            currentHeight++;
        }
    }
    [ContextMenu("Generate Staircase (Edit Mode)")]
    public void GenerateStaircaseAreaEditMode()
    {
        BuildAreaEditMode(isStaircase: true);
    }

    [ContextMenu("Generate Random Terrain (Edit Mode)")]
    public void GenerateRandomAreaEditMode()
    {
        BuildAreaEditMode(isStaircase: false);
    }

    private void BuildAreaEditMode(bool isStaircase)
    {
        Vector2Int origin = Vector2Int.zero;
        Vector2Int size = new Vector2Int(10, 10);

        for (int x = 0; x < size.x; x++)
        {
            int targetHeight = isStaircase
                ? Mathf.Clamp(x, _minHeight, _maxHeight)
                : Random.Range(_minHeight, _maxHeight + 1);

            for (int y = 0; y < size.y; y++)
            {
                Vector2Int column = new Vector2Int(origin.x + x, origin.y + y);
                for (int z = 0; z <= targetHeight; z++)
                {
                    _tileManager.SetGridTileEditModeSafe(new Vector3Int(column.x, column.y, z), _terrain);
                }
            }
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(_tileManager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
    [ContextMenu("Clear All Tiles (Edit Mode)")]
    public void ClearAllTilesEditMode()
    {
        ClearTilemapEditMode(_tileManager.GridTilemapBounds(), isWater: false);
        ClearTilemapEditMode(_tileManager.WaterTilemapBounds(), isWater: true);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(_tileManager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void ClearTilemapEditMode(BoundsInt bounds, bool isWater)
    {
        foreach (Vector3Int position in bounds.allPositionsWithin)
        {
            if (isWater)
                _tileManager.ClearWaterTileEditModeSafe(position);
            else
                _tileManager.RemoveGridTileEditModeSafe(position);
        }
    }
    [Header("Water (Edit Mode)")]
    [SerializeField] private Vector2Int _waterOrigin = new Vector2Int(3, 3);
    [SerializeField] private Vector2Int _waterSize = new Vector2Int(3, 3);
    [SerializeField] private int _waterZ = 0;

    [ContextMenu("Place Water Pool (Edit Mode)")]
    public void PlaceWaterPoolEditMode()
    {
        for (int x = 0; x < _waterSize.x; x++)
        {
            for (int y = 0; y < _waterSize.y; y++)
            {
                Vector3Int position = new Vector3Int(_waterOrigin.x + x, _waterOrigin.y + y, _waterZ);
                _tileManager.SetWaterTileEditModeSafe(position);
            }
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(_tileManager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
}