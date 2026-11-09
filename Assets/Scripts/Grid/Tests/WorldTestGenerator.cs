using UnityEngine;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using Hydrosphere.Rendering;

namespace Hydrosphere.GridSystem
{
    public class WorldTestGenerator : MonoBehaviour
    {
        public TerrainGenerator TerrainGenerator;
        [SerializeField] private WorldTileRenderer _worldTileRenderer;
        [SerializeField] private TileManager _tileManager;
        [SerializeField] private TerrainType _terrain = TerrainType.Loam;
        [SerializeField] private int _minHeight = 0;
        [SerializeField] private int _maxHeight = 5;

        [Header("Edit Mode Area")]
        [SerializeField] private Vector2Int _editModeOrigin = Vector2Int.zero;
        [SerializeField] private Vector2Int _editModeSize = new Vector2Int(10, 10);

        private void Awake()
        {
            if (TerrainGenerator == null)
                TerrainGenerator = GetComponent<TerrainGenerator>();
        }

        [ContextMenu("Generate Perlin Terrain (Edit Mode)")]
        public void GeneratePerlinAreaEditMode()
        {
            if (TerrainGenerator == null)
                TerrainGenerator = GetComponent<TerrainGenerator>(); // Awake does not run in edit mode

            GenerateArea(_editModeOrigin, _editModeSize);

    #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(_tileManager);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    #endif
        }

        // Sets tiles directly (no per-block water flow),
        // so every column is rebuilt exactly to its target height — higher or lower than before.
        private void GenerateArea(Vector2Int origin, Vector2Int size)
        {
            TerrainGenerator.Initialize(); // New seed each generate when Randomize Seed is on

            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    Vector2Int column = new Vector2Int(origin.x + x, origin.y + y);
                    float rawHeight = TerrainGenerator.GetHeightAtPosition(column.x, column.y);
                    int targetHeight = Mathf.Clamp(Mathf.RoundToInt(rawHeight), _minHeight, _maxHeight);
                    BuildColumnTo(column, targetHeight);
                }
            }
        }

        private void BuildColumnTo(Vector2Int column, int targetHeight)
        {
            // Remove anything above the target left over from a previous, taller column.
            // Clears up to the height limit instead of reading the column height: this runs in edit mode,
            // where GridManager has no cells. RemoveGridTile skips positions without a tile.
            for (int z = _tileManager.MaxElevation; z > targetHeight; z--)
                _tileManager.RemoveGridTile(new Vector3Int(column.x, column.y, z));

            // Only the top block is Surface (grass); everything buried under it is bare soil
            for (int z = 0; z <= targetHeight; z++)
                _tileManager.AddGridTile(new Vector3Int(column.x, column.y, z), _terrain, useSurface: z == targetHeight);
        }

        [ContextMenu("Clear All Tiles (Edit Mode)")]
        public void ClearAllTilesEditMode()
        {
            ClearTilemapEditMode(_tileManager.GridTilemapBounds(), isWater: false);
            ClearTilemapEditMode(_worldTileRenderer.TilemapBounds(), isWater: true);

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
                    _worldTileRenderer.RemoveWaterTile(position);
                else
                    _tileManager.RemoveGridTile(position);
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
                    _worldTileRenderer.UpdateWaterTile(position, 1f);
                }
            }

    #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(_worldTileRenderer);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    #endif
        }

        // Waterfall test: a high plateau with a pool on top, a middle step, then low ground,
        // so water has to fall off two ledges. Heights are the top block's z.
        private const int k_PlateauHeight = 3;
        private const int k_PlateauWidth = 6;
        private const int k_StepHeight = 1;
        private const int k_StepWidth = 2;
        private const int k_LowHeight = 0;

        // Issue #31 check: one water cell boxed in by ground on the low side.
        // Dig any block next to it and the water should flow out straight away.
        private static readonly Vector2Int k_PitCenter = new Vector2Int(10, 1);

        [Header("Waterfall Test (Edit Mode)")]
        [SerializeField] private Vector2Int _waterfallSize = new Vector2Int(12, 8);
        [SerializeField] private Vector2Int _poolOrigin = new Vector2Int(0, 2);
        [SerializeField] private Vector2Int _poolSize = new Vector2Int(3, 4);

        // Clears the map, then builds the cliff and the pool from _editModeOrigin.
        [ContextMenu("Build Waterfall Test (Edit Mode)")]
        public void BuildWaterfallTestEditMode()
        {
            FindMissingReferences();
            ClearAllTilesEditMode();

            for (int x = 0; x < _waterfallSize.x; x++)
            {
                int height = x < k_PlateauWidth ? k_PlateauHeight
                           : x < k_PlateauWidth + k_StepWidth ? k_StepHeight
                           : k_LowHeight;

                for (int y = 0; y < _waterfallSize.y; y++)
                {
                    bool isPitCenter = x == k_PitCenter.x && y == k_PitCenter.y;
                    bool isPitWall = !isPitCenter && Mathf.Abs(x - k_PitCenter.x) <= 1 && Mathf.Abs(y - k_PitCenter.y) <= 1;

                    BuildColumnTo(new Vector2Int(_editModeOrigin.x + x, _editModeOrigin.y + y), isPitWall ? k_StepHeight : height);
                }
            }

            _worldTileRenderer.UpdateWaterTile(new Vector3Int(_editModeOrigin.x + k_PitCenter.x, _editModeOrigin.y + k_PitCenter.y, k_LowHeight + 1), 1f);

            // Water sits in the empty cell right above the plateau's top block
            for (int x = 0; x < _poolSize.x; x++)
            {
                for (int y = 0; y < _poolSize.y; y++)
                {
                    var position = new Vector3Int(_editModeOrigin.x + _poolOrigin.x + x, _editModeOrigin.y + _poolOrigin.y + y, k_PlateauHeight + 1);
                    _worldTileRenderer.UpdateWaterTile(position, 1f);
                }
            }

    #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(_worldTileRenderer);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    #endif
        }

        // Lets the generator be dropped into any scene without wiring it up by hand.
        private void FindMissingReferences()
        {
            if (_tileManager == null)
                _tileManager = FindFirstObjectByType<TileManager>();

            if (_worldTileRenderer == null)
                _worldTileRenderer = FindFirstObjectByType<WorldTileRenderer>();
        }
    }
}
